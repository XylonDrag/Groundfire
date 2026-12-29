// Multiplayer prototype (Jesse, 2026-12-29) — additive, single-player untouched.
// Co-op, up to 64 players (Epic Online Services lobby ceiling; EOS is the
// free internet route: no CCU fees, public matchmaking + join-code lobbies).
// This build section ships the transport-agnostic session layer over plain
// UDP with zero new packages, so it cannot break the Android build:
//   * Public matchmaking: LAN discovery beacons (Find Public Games).
//   * Friends: join code (encodes host endpoint + mode + world).
//   * Internet public matchmaking / NAT relay = EOS adapter, next section,
//     once Jesse creates the free Epic product (see MULTIPLAYER.md).
// Modes (Jesse): 1 = One Planet + One Space Area (session locked to the
// host's world; planet surface/sky and that world's space area only).
//                2 = Entire Map (whole galaxy; players travel anywhere,
// proxies appear when players share a world + zone).
// Saves are never read or written by this file.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Groundfire
{
    public class MultiplayerPrototype : MonoBehaviour
    {
        public const int MaxPlayersFreeCeiling = 64; // EOS lobby max, $0 CCU
        public const int MinPlayers = 10;
        private const int BasePort = 7777;
        private const int DiscoveryPort = 7778;
        private const string GameTag = "Groundfire";
        private const int Protocol = 1;

        private static MultiplayerPrototype instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            GameObject go = new GameObject("MultiplayerPrototype");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MultiplayerPrototype>();
        }

        // 2026-12-29 (Jesse): no MULTIPLAYER button top-right in
        // game. Multiplayer setup is its own page, opened from
        // the MULTIPLAYER button on the main menu (same style as
        // the other menu buttons).
        public static void OpenSetupPage()
        {
            Boot();
            if (instance != null) instance.panelOpen = true;
        }

        public static void CloseSetupPage()
        {
            if (instance != null) instance.panelOpen = false;
        }

        private enum Mode { PlanetAndSpace = 1, EntireMap = 2 }

        private class Peer
        {
            public int Id;
            public string Name = "Player";
            public IPEndPoint EndPoint;
            public int World;
            public int Zone; // 0 planet, 1 space
            public int Vehicle;
            public Vector3 Pos;
            public Quaternion Rot = Quaternion.identity;
            public float LastSeen;
            public GameObject Proxy;
            public TextMesh Label;
        }

        private class PublicGame
        {
            public string HostName;
            public int ModeValue;
            public int World;
            public int Players;
            public int MaxPlayers;
            public IPEndPoint EndPoint;
            public float SeenAt;
        }

        private UdpClient udp;
        private UdpClient discovery;
        private bool isHost;
        private bool inSession;
        private int myId;
        private int nextId = 2;
        private Mode mode = Mode.PlanetAndSpace;
        private bool publicGame = true;
        private int maxPlayers = MaxPlayersFreeCeiling;
        private int sessionWorld;
        private string playerName = "Player";
        private string joinCodeInput = "";
        private string status = "Not connected.";
        private string myJoinCode = "";
        private IPEndPoint hostEndPoint;
        private bool panelOpen;
        private float sendTimer;
        private float beaconTimer;
        private float discoverUntil;
        private readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>();
        private readonly Dictionary<string, Peer> peersByEndPoint = new Dictionary<string, Peer>();
        private readonly List<PublicGame> publicGames = new List<PublicGame>();

        private void Awake()
        {
            playerName = PlayerPrefs.GetString("mp_name", "Player");
        }

        private void OnDestroy() { LeaveSession(false); }

        // ---------- session control ----------

        private void StartHost()
        {
            LeaveSession(false);
            try
            {
                int port = BasePort;
                while (true)
                {
                    try { udp = new UdpClient(port); break; }
                    catch (SocketException) { port++; if (port > BasePort + 20) throw; }
                }
                udp.Client.Blocking = false;
                isHost = true;
                inSession = true;
                myId = 1;
                sessionWorld = (int)GameManager.CurrentWorld;
                myJoinCode = EncodeJoinCode(LocalIPv4(), port, (int)mode, sessionWorld);
                status = "Hosting " + ModeName(mode) + " — up to " + maxPlayers +
                         " players. Join code: " + myJoinCode +
                         (publicGame ? " (also listed in Public Games on this Wi-Fi)" : " (friends code only)");
            }
            catch (Exception e) { status = "Host failed: " + e.Message; LeaveSession(false); }
        }

        private void JoinByCode(string code)
        {
            IPAddress ip; int port; int modeValue; int world;
            if (!DecodeJoinCode(code, out ip, out port, out modeValue, out world))
            {
                // Also accept a raw ip:port typed by hand.
                string[] parts = (code ?? "").Trim().Split(':');
                if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out ip) ||
                    !int.TryParse(parts[1], out port))
                {
                    status = "That join code did not read. Check it and try again.";
                    return;
                }
                modeValue = 0; world = -1;
            }
            Join(new IPEndPoint(ip, port));
        }

        private void Join(IPEndPoint host)
        {
            LeaveSession(false);
            try
            {
                udp = new UdpClient(0);
                udp.Client.Blocking = false;
                hostEndPoint = host;
                isHost = false;
                inSession = true;
                myId = 0;
                SendTo(host, "HELLO|" + Protocol + "|" + GameTag + "|" + Clean(playerName) +
                             "|" + Application.version);
                status = "Joining " + host + " …";
            }
            catch (Exception e) { status = "Join failed: " + e.Message; LeaveSession(false); }
        }

        private void LeaveSession(bool notify)
        {
            if (udp != null)
            {
                try
                {
                    if (notify && inSession)
                    {
                        if (isHost) Broadcast("HOSTLEFT");
                        else if (hostEndPoint != null) SendTo(hostEndPoint, "BYE|" + myId);
                    }
                }
                catch { }
                try { udp.Close(); } catch { }
                udp = null;
            }
            foreach (Peer p in peers.Values) DestroyProxy(p);
            peers.Clear();
            peersByEndPoint.Clear();
            inSession = false;
            isHost = false;
            myId = 0;
            myJoinCode = "";
            hostEndPoint = null;
        }

        // ---------- networking ----------

        private void Update()
        {
            PollDiscovery();
            if (!inSession || udp == null) { UpdateProxies(); return; }
            PollUdp();

            sendTimer -= Time.deltaTime;
            if (sendTimer <= 0f)
            {
                sendTimer = 0.1f; // 10 Hz state
                string state = BuildState();
                if (isHost) Broadcast(state);
                else if (hostEndPoint != null && myId != 0) SendTo(hostEndPoint, state);
            }

            if (isHost && publicGame)
            {
                beaconTimer -= Time.deltaTime;
                if (beaconTimer <= 0f)
                {
                    beaconTimer = 2f;
                    SendBeacon();
                }
            }

            // Drop silent peers (host side) / detect dead host (client side).
            float now = Time.time;
            List<int> drop = null;
            foreach (KeyValuePair<int, Peer> kv in peers)
            {
                if (now - kv.Value.LastSeen > 8f)
                {
                    if (drop == null) drop = new List<int>();
                    drop.Add(kv.Key);
                }
            }
            if (drop != null)
            {
                foreach (int id in drop)
                {
                    Peer p;
                    if (peers.TryGetValue(id, out p))
                    {
                        DestroyProxy(p);
                        peers.Remove(id);
                        if (p.EndPoint != null) peersByEndPoint.Remove(p.EndPoint.ToString());
                        if (isHost) Broadcast("LEFT|" + id);
                    }
                }
            }
            UpdateProxies();
        }

        private void PollUdp()
        {
            try
            {
                while (udp != null && udp.Available > 0)
                {
                    IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = udp.Receive(ref from);
                    Handle(Encoding.UTF8.GetString(data), from);
                }
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }

        private void Handle(string msg, IPEndPoint from)
        {
            string[] f = msg.Split('|');
            if (f.Length == 0) return;
            switch (f[0])
            {
                case "HELLO":
                    if (!isHost || f.Length < 5) return;
                    if (f[2] != GameTag)
                    {
                        SendTo(from, "REJECT|Different game — Groundfire and Commercial do not cross-play.");
                        return;
                    }
                    if (peers.Count + 1 >= maxPlayers)
                    {
                        SendTo(from, "REJECT|Session full (" + maxPlayers + " players).");
                        return;
                    }
                    Peer existing;
                    if (peersByEndPoint.TryGetValue(from.ToString(), out existing))
                    {
                        SendTo(from, Welcome(existing.Id));
                        return;
                    }
                    Peer peer = new Peer
                    {
                        Id = nextId++,
                        Name = f[3],
                        EndPoint = from,
                        LastSeen = Time.time,
                        World = sessionWorld
                    };
                    peers[peer.Id] = peer;
                    peersByEndPoint[from.ToString()] = peer;
                    SendTo(from, Welcome(peer.Id));
                    Broadcast("JOINED|" + peer.Id + "|" + Clean(peer.Name));
                    status = peer.Name + " joined (" + (peers.Count + 1) + "/" + maxPlayers + ").";
                    break;
                case "WELCOME":
                    if (f.Length < 5) return;
                    myId = ParseInt(f[1]);
                    mode = (Mode)ParseInt(f[2]);
                    sessionWorld = ParseInt(f[3]);
                    maxPlayers = ParseInt(f[4]);
                    status = "Connected — " + ModeName(mode) + ", up to " + maxPlayers +
                             " players. Load your save / start playing; co-op proxies appear in-world.";
                    break;
                case "REJECT":
                    status = f.Length > 1 ? f[1] : "Join rejected.";
                    LeaveSession(false);
                    break;
                case "STATE":
                    ApplyState(f, from);
                    if (isHost) RelayExcept(msg, from);
                    break;
                case "JOINED":
                    status = (f.Length > 2 ? f[2] : "A player") + " joined the session.";
                    break;
                case "LEFT":
                    int leftId = f.Length > 1 ? ParseInt(f[1]) : 0;
                    Peer left;
                    if (peers.TryGetValue(leftId, out left))
                    {
                        DestroyProxy(left);
                        peers.Remove(leftId);
                    }
                    break;
                case "BYE":
                    if (isHost)
                    {
                        Peer bye;
                        if (peersByEndPoint.TryGetValue(from.ToString(), out bye))
                        {
                            DestroyProxy(bye);
                            peers.Remove(bye.Id);
                            peersByEndPoint.Remove(from.ToString());
                            Broadcast("LEFT|" + bye.Id);
                        }
                    }
                    break;
                case "HOSTLEFT":
                    status = "Host left — session ended. Your save is untouched.";
                    LeaveSession(false);
                    break;
            }
        }

        private string Welcome(int id)
        {
            return "WELCOME|" + id + "|" + (int)mode + "|" + sessionWorld + "|" + maxPlayers;
        }

        private string BuildState()
        {
            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            int vehicle = 0;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                pos = gm.PlayerVehicle.transform.position;
                rot = gm.PlayerVehicle.transform.rotation;
                vehicle = (int)gm.CurrentVehicle;
            }
            int zone = JumpGateSystem.IsInSpace ? 1 : 0;
            CultureInfo inv = CultureInfo.InvariantCulture;
            return string.Join("|", new[]
            {
                "STATE", myId.ToString(inv), Clean(playerName),
                ((int)GameManager.CurrentWorld).ToString(inv), zone.ToString(inv),
                vehicle.ToString(inv),
                pos.x.ToString("F2", inv), pos.y.ToString("F2", inv), pos.z.ToString("F2", inv),
                rot.x.ToString("F3", inv), rot.y.ToString("F3", inv),
                rot.z.ToString("F3", inv), rot.w.ToString("F3", inv)
            });
        }

        private void ApplyState(string[] f, IPEndPoint from)
        {
            if (f.Length < 13) return;
            int id = ParseInt(f[1]);
            if (id == myId || id == 0) return;
            Peer p;
            if (!peers.TryGetValue(id, out p))
            {
                p = new Peer { Id = id, EndPoint = from };
                peers[id] = p;
            }
            p.Name = f[2];
            p.World = ParseInt(f[3]);
            p.Zone = ParseInt(f[4]);
            p.Vehicle = ParseInt(f[5]);
            p.Pos = new Vector3(ParseFloat(f[6]), ParseFloat(f[7]), ParseFloat(f[8]));
            p.Rot = new Quaternion(ParseFloat(f[9]), ParseFloat(f[10]),
                                   ParseFloat(f[11]), ParseFloat(f[12]));
            p.LastSeen = Time.time;
        }

        private void Broadcast(string msg)
        {
            foreach (Peer p in peers.Values)
                if (p.EndPoint != null) SendTo(p.EndPoint, msg);
        }

        private void RelayExcept(string msg, IPEndPoint except)
        {
            foreach (Peer p in peers.Values)
                if (p.EndPoint != null && !p.EndPoint.Equals(except)) SendTo(p.EndPoint, msg);
        }

        private void SendTo(IPEndPoint to, string msg)
        {
            if (udp == null || to == null) return;
            byte[] data = Encoding.UTF8.GetBytes(msg);
            try { udp.Send(data, data.Length, to); } catch { }
        }

        // ---------- public matchmaking (LAN discovery; EOS = internet) ----------

        private void SendBeacon()
        {
            try
            {
                if (discovery == null)
                {
                    discovery = new UdpClient();
                    discovery.EnableBroadcast = true;
                    discovery.Client.Blocking = false;
                }
                int port = ((IPEndPoint)udp.Client.LocalEndPoint).Port;
                string msg = "PUBLIC|" + GameTag + "|" + Clean(playerName) + "|" + (int)mode +
                             "|" + sessionWorld + "|" + (peers.Count + 1) + "|" + maxPlayers +
                             "|" + port;
                byte[] data = Encoding.UTF8.GetBytes(msg);
                discovery.Send(data, data.Length,
                    new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
            }
            catch { }
        }

        private void FindPublicGames()
        {
            publicGames.Clear();
            try
            {
                if (discovery != null) { discovery.Close(); discovery = null; }
                discovery = new UdpClient(DiscoveryPort);
                discovery.Client.Blocking = false;
                discoverUntil = Time.time + 4f;
                status = "Searching public games on this Wi-Fi …";
            }
            catch (Exception e) { status = "Search failed: " + e.Message; }
        }

        private void PollDiscovery()
        {
            if (discovery == null || Time.time > discoverUntil || inSession) return;
            try
            {
                while (discovery.Available > 0)
                {
                    IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = discovery.Receive(ref from);
                    string[] f = Encoding.UTF8.GetString(data).Split('|');
                    if (f.Length < 8 || f[0] != "PUBLIC" || f[1] != GameTag) continue;
                    IPEndPoint host = new IPEndPoint(from.Address, ParseInt(f[7]));
                    PublicGame g = publicGames.Find(x => x.EndPoint.Equals(host));
                    if (g == null) { g = new PublicGame { EndPoint = host }; publicGames.Add(g); }
                    g.HostName = f[2];
                    g.ModeValue = ParseInt(f[3]);
                    g.World = ParseInt(f[4]);
                    g.Players = ParseInt(f[5]);
                    g.MaxPlayers = ParseInt(f[6]);
                    g.SeenAt = Time.time;
                }
            }
            catch { }
        }

        // ---------- proxies ----------

        private void UpdateProxies()
        {
            int myWorld = (int)GameManager.CurrentWorld;
            int myZone = JumpGateSystem.IsInSpace ? 1 : 0;
            foreach (Peer p in peers.Values)
            {
                bool samePlace = p.World == myWorld && p.Zone == myZone;
                if (mode == Mode.PlanetAndSpace)
                    samePlace = samePlace && myWorld == sessionWorld;
                if (!samePlace)
                {
                    if (p.Proxy != null) p.Proxy.SetActive(false);
                    continue;
                }
                if (p.Proxy == null) CreateProxy(p);
                p.Proxy.SetActive(true);
                p.Proxy.transform.position = Vector3.Lerp(
                    p.Proxy.transform.position, p.Pos, 1f - Mathf.Exp(-10f * Time.deltaTime));
                p.Proxy.transform.rotation = Quaternion.Slerp(
                    p.Proxy.transform.rotation, p.Rot, 1f - Mathf.Exp(-10f * Time.deltaTime));
                if (p.Label != null)
                {
                    p.Label.text = p.Name;
                    Camera cam = Camera.main;
                    if (cam != null)
                        p.Label.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private void CreateProxy(Peer p)
        {
            p.Proxy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            p.Proxy.name = "CoopProxy_" + p.Id;
            Collider col = p.Proxy.GetComponent<Collider>();
            if (col != null) Destroy(col);
            p.Proxy.transform.localScale = new Vector3(3f, 3f, 6f);
            p.Proxy.transform.position = p.Pos;
            Renderer r = p.Proxy.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                if (m.shader == null) m = new Material(Shader.Find("Standard"));
                m.color = Color.HSVToRGB((p.Id * 0.618f) % 1f, 0.75f, 1f);
                r.material = m;
            }
            GameObject labelGo = new GameObject("Nameplate");
            labelGo.transform.SetParent(p.Proxy.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            p.Label = labelGo.AddComponent<TextMesh>();
            p.Label.anchor = TextAnchor.MiddleCenter;
            p.Label.fontSize = 48;
            p.Label.characterSize = 0.08f;
            p.Label.color = Color.white;
            DontDestroyOnLoad(p.Proxy);
        }

        private void DestroyProxy(Peer p)
        {
            if (p != null && p.Proxy != null) Destroy(p.Proxy);
            if (p != null) p.Proxy = null;
        }

        // ---------- join code ----------

        private static readonly char[] CodeAlphabet =
            "ABCDEFGHJKMNPQRSTUVWXYZ23456789".ToCharArray();

        private static string EncodeJoinCode(IPAddress ip, int port, int modeValue, int world)
        {
            byte[] b = ip.GetAddressBytes();
            if (b.Length != 4) b = new byte[] { 127, 0, 0, 1 };
            byte[] payload = new byte[9];
            Array.Copy(b, payload, 4);
            payload[4] = (byte)(port >> 8);
            payload[5] = (byte)port;
            payload[6] = (byte)modeValue;
            payload[7] = (byte)(world >> 8);
            payload[8] = (byte)world;
            StringBuilder sb = new StringBuilder();
            int buffer = 0, bits = 0;
            foreach (byte by in payload)
            {
                buffer = (buffer << 8) | by;
                bits += 8;
                while (bits >= 5)
                {
                    bits -= 5;
                    sb.Append(CodeAlphabet[(buffer >> bits) & 31]);
                }
            }
            if (bits > 0) sb.Append(CodeAlphabet[(buffer << (5 - bits)) & 31]);
            string raw = sb.ToString();
            return raw.Length > 8 ? raw.Substring(0, 8) + "-" + raw.Substring(8) : raw;
        }

        private static bool DecodeJoinCode(string code, out IPAddress ip, out int port,
                                           out int modeValue, out int world)
        {
            ip = null; port = 0; modeValue = 0; world = -1;
            if (string.IsNullOrEmpty(code)) return false;
            string raw = code.Trim().ToUpperInvariant().Replace("-", "").Replace(" ", "");
            List<byte> bytes = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (char c in raw)
            {
                int v = Array.IndexOf(CodeAlphabet, c);
                if (v < 0) return false;
                buffer = (buffer << 5) | v;
                bits += 5;
                if (bits >= 8)
                {
                    bits -= 8;
                    bytes.Add((byte)((buffer >> bits) & 255));
                }
            }
            if (bytes.Count < 9) return false;
            ip = new IPAddress(new[] { bytes[0], bytes[1], bytes[2], bytes[3] });
            port = (bytes[4] << 8) | bytes[5];
            modeValue = bytes[6];
            world = (bytes[7] << 8) | bytes[8];
            return port > 0;
        }

        private static IPAddress LocalIPv4()
        {
            try
            {
                foreach (IPAddress a in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (a.AddressFamily == AddressFamily.InterNetwork) return a;
            }
            catch { }
            return IPAddress.Loopback;
        }

        // ---------- UI ----------

        private void OnGUI()
        {
            // Own setup page only (opened from main menu) — no
            // persistent top-right button over gameplay.
            if (!panelOpen) return;
            float w = Screen.width;
            float h = Screen.height;
            // Full-page backdrop so setup reads as its own page,
            // not a popup over the menu/game.
            GUI.Box(new Rect(0f, 0f, w, h), "");
            float pw = Mathf.Min(760f, w - 32f);
            float ph = Mathf.Min(640f, h - 32f);
            Rect panel = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
            GUI.Box(panel, "");
            GUILayout.BeginArea(new Rect(panel.x + 18f, panel.y + 14f, pw - 36f, ph - 28f));
            GUILayout.Label("MULTIPLAYER CO-OP — up to " + MaxPlayersFreeCeiling +
                            " players, free (no per-player fees)");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Your name:", GUILayout.Width(90f));
            string newName = GUILayout.TextField(playerName, 20);
            if (newName != playerName)
            {
                playerName = newName;
                PlayerPrefs.SetString("mp_name", playerName);
            }
            GUILayout.EndHorizontal();

            if (!inSession)
            {
                GUILayout.Space(6f);
                GUILayout.Label("Mode:");
                if (GUILayout.Toggle(mode == Mode.PlanetAndSpace,
                        " 1 — One Planet + One Space Area (session locked to host's world)"))
                    mode = Mode.PlanetAndSpace;
                if (GUILayout.Toggle(mode == Mode.EntireMap,
                        " 2 — Entire Map (whole galaxy, travel anywhere)"))
                    mode = Mode.EntireMap;
                publicGame = GUILayout.Toggle(publicGame,
                    " Public game (listed in Public Games; off = friends join-code only)");
                GUILayout.BeginHorizontal();
                GUILayout.Label("Max players: " + maxPlayers, GUILayout.Width(130f));
                maxPlayers = Mathf.RoundToInt(GUILayout.HorizontalSlider(
                    maxPlayers, MinPlayers, MaxPlayersFreeCeiling));
                GUILayout.EndHorizontal();
                if (GUILayout.Button("HOST GAME", GUILayout.Height(48f))) StartHost();
                GUILayout.Space(6f);
                if (GUILayout.Button("FIND PUBLIC GAMES", GUILayout.Height(48f))) FindPublicGames();
                foreach (PublicGame g in publicGames)
                {
                    string label = g.HostName + " — " + ModeName((Mode)g.ModeValue) +
                                   " — " + g.Players + "/" + g.MaxPlayers + " players  [JOIN]";
                    if (GUILayout.Button(label, GUILayout.Height(40f))) Join(g.EndPoint);
                }
                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                joinCodeInput = GUILayout.TextField(joinCodeInput, 24);
                if (GUILayout.Button("JOIN WITH CODE", GUILayout.Width(170f), GUILayout.Height(40f)))
                    JoinByCode(joinCodeInput);
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label((isHost ? "Hosting" : "Joined") + " — " + ModeName(mode) +
                                " — " + (peers.Count + 1) + "/" + maxPlayers + " players");
                if (isHost && myJoinCode.Length > 0)
                    GUILayout.Label("Friends join code: " + myJoinCode);
                foreach (Peer p in peers.Values)
                    GUILayout.Label("• " + p.Name + " — world " + p.World +
                                    (p.Zone == 1 ? " (space)" : " (planet)"));
                GUILayout.Space(8f);
                if (GUILayout.Button("LEAVE SESSION", GUILayout.Height(48f)))
                {
                    LeaveSession(true);
                    status = "Left session. Your save is untouched.";
                }
            }
            GUILayout.Space(8f);
            GUILayout.Label(status);
            GUILayout.Label("Then load your save / play as normal — co-op players " +
                            "appear in-world with nameplates. Internet public " +
                            "matchmaking arrives with the free Epic Online " +
                            "Services step (see MULTIPLAYER.md).");
            if (GUILayout.Button("BACK", GUILayout.Height(48f))) panelOpen = false;
            GUILayout.EndArea();
        }

        private static string ModeName(Mode m)
        {
            return m == Mode.EntireMap ? "Entire Map" : "One Planet + One Space Area";
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Player";
            return s.Replace("|", " ").Trim();
        }

        private static int ParseInt(string s)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        private static float ParseFloat(string s)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0f;
        }
    }
}
