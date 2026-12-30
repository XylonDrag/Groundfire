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
using UnityEngine.UI;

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
            OpenSetupPage(null);
        }

        // onBack runs when BACK is tapped (main menu restores
        // itself there — it hides while this page is up).
        public static void OpenSetupPage(Action onBack)
        {
            Boot();
            if (instance != null)
            {
                instance.onPageBack = onBack;
                instance.ShowPage();
            }
        }

        public static void CloseSetupPage()
        {
            if (instance != null) instance.HidePage();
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
            if (panelOpen) RefreshPage(false);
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

        // ---------- UI: own page, main-menu style ----------
        // 2026-12-30 (Jesse screenshot): this was an IMGUI overlay
        // drawn transparent over the main-menu buttons. It is now
        // a real Unity UI page like the rest of the menu: opaque
        // splash backdrop + opaque panel, gold beveled pill
        // buttons (BeveledButtonStyle, same as MainMenuUI),
        // canvas sortingOrder 70 above the menu's 60, and the
        // main menu hides itself while this page is up (BACK
        // restores it). Host mode choice is explicit: two big
        // HOST PICKS buttons, selected one gold with a check.
        private GameObject pageObj;
        private GameObject setupGroup;
        private GameObject sessionGroup;
        private Button modePlanetButton;
        private Button modeMapButton;
        private Text modePlanetLabel;
        private Text modeMapLabel;
        private Text publicLabel;
        private Text maxPlayersLabel;
        private Text statusLabel;
        private Text sessionInfoLabel;
        private Text publicEmptyLabel;
        private Transform publicListRoot;
        private InputField nameField;
        private InputField codeField;
        private Action onPageBack;
        private Mode shownMode;
        private bool shownPublic;
        private int shownMaxPlayers = -1;
        private bool shownInSession;
        private string shownPublicSignature = null;
        private bool pageBuilt;

        private void ShowPage()
        {
            if (!pageBuilt) BuildPage();
            panelOpen = true;
            if (pageObj != null) pageObj.SetActive(true);
            shownPublicSignature = null; // force list refresh
            RefreshPage(true);
        }

        private void HidePage()
        {
            panelOpen = false;
            if (pageObj != null) pageObj.SetActive(false);
            Action back = onPageBack;
            onPageBack = null;
            if (back != null) back();
        }

        private static Font PageFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void Place(GameObject go, float x, float y, float w, float h)
        {
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        private Text PageText(Transform parent, string name, string content,
            int fontSize, Color color, TextAnchor anchor,
            float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = PageFont();
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = anchor;
            t.text = content;
            t.raycastTarget = false;
            Place(go, x, y, w, h);
            return t;
        }

        private Button PageButton(Transform parent, string name, string label,
            int fontSize, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>();
            Button b = go.AddComponent<Button>();
            BeveledButtonStyle.Apply(b);
            b.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null) b.onClick.AddListener(onClick);
            Text t = PageText(go.transform, "Label", label, fontSize,
                Color.white, TextAnchor.MiddleCenter, 0f, 0f, w, h);
            RectTransform tr = t.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(8f, 2f);
            tr.offsetMax = new Vector2(-8f, -2f);
            Place(go, x, y, w, h);
            return b;
        }

        private InputField PageField(Transform parent, string name,
            string placeholder, float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 1f);
            Text text = PageText(go.transform, "Text", "", 22,
                Color.white, TextAnchor.MiddleLeft, 0f, 0f, w, h);
            RectTransform tr = text.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(12f, 0f); tr.offsetMax = new Vector2(-12f, 0f);
            Text ph = PageText(go.transform, "Placeholder", placeholder, 20,
                new Color(0.55f, 0.6f, 0.7f, 1f), TextAnchor.MiddleLeft, 0f, 0f, w, h);
            RectTransform pr = ph.rectTransform;
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
            pr.offsetMin = new Vector2(12f, 0f); pr.offsetMax = new Vector2(-12f, 0f);
            InputField field = go.GetComponent<InputField>();
            field.textComponent = text;
            field.placeholder = ph;
            Place(go, x, y, w, h);
            return field;
        }

        private void BuildPage()
        {
            pageBuilt = true;
            pageObj = new GameObject("MultiplayerPageCanvas");
            pageObj.transform.SetParent(transform, false);
            Canvas canvas = pageObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 70; // above main menu (60)
            CanvasScaler scaler = pageObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            pageObj.AddComponent<GraphicRaycaster>();

            // Opaque backdrop: same splash art as the main menu,
            // full-screen, so no menu button shows through.
            GameObject backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(pageObj.transform, false);
            Image backdropImage = backdrop.AddComponent<Image>();
            backdropImage.color = new Color(0.06f, 0.05f, 0.04f, 1f);
            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            Texture2D splashArt = Resources.Load<Texture2D>(MainMenuUI.MainMenuArtPath);
            GameObject splashGO = new GameObject("SplashImage");
            splashGO.transform.SetParent(pageObj.transform, false);
            RawImage splashImage = splashGO.AddComponent<RawImage>();
            splashImage.texture = splashArt;
            splashImage.color = Color.white;
            splashImage.raycastTarget = true; // blocks taps to anything behind
            RectTransform splashRect = splashGO.GetComponent<RectTransform>();
            splashRect.anchorMin = Vector2.zero;
            splashRect.anchorMax = Vector2.one;
            splashRect.offsetMin = Vector2.zero;
            splashRect.offsetMax = Vector2.zero;

            GameObject scrimGO = new GameObject("Scrim");
            scrimGO.transform.SetParent(pageObj.transform, false);
            Image scrim = scrimGO.AddComponent<Image>();
            scrim.color = new Color(0f, 0f, 0f, 0.74f);
            RectTransform scrimRect = scrimGO.GetComponent<RectTransform>();
            scrimRect.anchorMin = Vector2.zero;
            scrimRect.anchorMax = Vector2.one;
            scrimRect.offsetMin = Vector2.zero;
            scrimRect.offsetMax = Vector2.zero;

            Color gold = new Color(1f, 0.72f, 0.15f, 1f);
            Color cream = new Color(0.85f, 0.82f, 0.75f, 1f);
            PageText(pageObj.transform, "Title", "MULTIPLAYER", 52, gold,
                TextAnchor.MiddleCenter, 0f, 288f, 900f, 64f);
            PageText(pageObj.transform, "Subtitle",
                "CO-OP  •  up to " + MaxPlayersFreeCeiling + " players, free (no per-player fees)",
                21, cream, TextAnchor.MiddleCenter, 0f, 250f, 900f, 30f);

            // Opaque panel holding every control.
            GameObject panel = new GameObject("Panel");
            panel.transform.SetParent(pageObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.08f, 0.10f, 0.98f);
            panel.AddComponent<RectTransform>();
            Place(panel, 0f, -25f, 1020f, 480f);

            setupGroup = new GameObject("SetupGroup");
            setupGroup.transform.SetParent(pageObj.transform, false);
            setupGroup.AddComponent<RectTransform>();
            Place(setupGroup, 0f, 0f, 1280f, 720f);

            // ---- left: HOST ----
            PageText(setupGroup.transform, "HostHeading", "HOST A GAME", 30, gold,
                TextAnchor.MiddleCenter, -255f, 182f, 450f, 40f);
            PageText(setupGroup.transform, "NameLabel", "Your name:", 20, cream,
                TextAnchor.MiddleRight, -430f, 150f, 110f, 40f);
            nameField = PageField(setupGroup.transform, "NameField", "Player",
                -215f, 150f, 310f, 42f);
            nameField.characterLimit = 20;
            nameField.text = playerName;
            nameField.onEndEdit.AddListener(delegate (string value)
            {
                playerName = string.IsNullOrEmpty(value) ? "Player" : value;
                PlayerPrefs.SetString("mp_name", playerName);
            });

            PageText(setupGroup.transform, "HostPicks", "HOST PICKS:", 22, gold,
                TextAnchor.MiddleLeft, -255f, 116f, 450f, 28f);
            modePlanetButton = PageButton(setupGroup.transform, "ModePlanetButton",
                "", 19, -255f, 76f, 450f, 60f,
                delegate { mode = Mode.PlanetAndSpace; RefreshPage(true); });
            modePlanetLabel = modePlanetButton.GetComponentInChildren<Text>();
            modeMapButton = PageButton(setupGroup.transform, "ModeMapButton",
                "", 19, -255f, 10f, 450f, 60f,
                delegate { mode = Mode.EntireMap; RefreshPage(true); });
            modeMapLabel = modeMapButton.GetComponentInChildren<Text>();

            Button publicButton = PageButton(setupGroup.transform, "PublicButton",
                "", 18, -255f, -42f, 450f, 44f,
                delegate { publicGame = !publicGame; RefreshPage(true); });
            publicLabel = publicButton.GetComponentInChildren<Text>();

            PageText(setupGroup.transform, "MaxLabel", "MAX PLAYERS", 20, cream,
                TextAnchor.MiddleLeft, -380f, -86f, 180f, 40f);
            PageButton(setupGroup.transform, "MaxMinus", "-10", 20,
                -250f, -86f, 70f, 42f,
                delegate
                {
                    maxPlayers = Mathf.Clamp(maxPlayers - 10, MinPlayers, MaxPlayersFreeCeiling);
                    RefreshPage(true);
                });
            maxPlayersLabel = PageText(setupGroup.transform, "MaxValue", "", 26, gold,
                TextAnchor.MiddleCenter, -175f, -86f, 70f, 42f);
            PageButton(setupGroup.transform, "MaxPlus", "+10", 20,
                -100f, -86f, 70f, 42f,
                delegate
                {
                    maxPlayers = Mathf.Clamp(maxPlayers + 10, MinPlayers, MaxPlayersFreeCeiling);
                    RefreshPage(true);
                });

            PageButton(setupGroup.transform, "HostButton", "HOST GAME", 26,
                -255f, -140f, 450f, 56f, delegate { StartHost(); RefreshPage(true); });

            // ---- right: JOIN ----
            PageText(setupGroup.transform, "JoinHeading", "JOIN A GAME", 30, gold,
                TextAnchor.MiddleCenter, 255f, 182f, 450f, 40f);
            PageButton(setupGroup.transform, "FindButton", "FIND PUBLIC GAMES", 24,
                255f, 142f, 450f, 52f, delegate { FindPublicGames(); RefreshPage(true); });
            GameObject listRoot = new GameObject("PublicList");
            listRoot.transform.SetParent(setupGroup.transform, false);
            listRoot.AddComponent<RectTransform>();
            Place(listRoot, 255f, 30f, 450f, 190f);
            publicListRoot = listRoot.transform;
            publicEmptyLabel = PageText(setupGroup.transform, "PublicEmpty",
                "No public games listed yet.\nTap FIND PUBLIC GAMES (same Wi-Fi), or join with a friend's code below.",
                18, cream, TextAnchor.MiddleCenter, 255f, 42f, 440f, 80f);
            PageText(setupGroup.transform, "CodeLabel", "Friends join code:", 20, cream,
                TextAnchor.MiddleLeft, 255f, -78f, 450f, 32f);
            codeField = PageField(setupGroup.transform, "CodeField", "XXXX-XXXX",
                255f, -112f, 450f, 44f);
            codeField.characterLimit = 24;
            PageButton(setupGroup.transform, "JoinCodeButton", "JOIN WITH CODE", 24,
                255f, -162f, 450f, 52f,
                delegate { JoinByCode(codeField != null ? codeField.text : ""); RefreshPage(true); });

            // ---- in-session view (replaces setup) ----
            sessionGroup = new GameObject("SessionGroup");
            sessionGroup.transform.SetParent(pageObj.transform, false);
            sessionGroup.AddComponent<RectTransform>();
            Place(sessionGroup, 0f, 0f, 1280f, 720f);
            sessionInfoLabel = PageText(sessionGroup.transform, "SessionInfo", "",
                24, cream, TextAnchor.MiddleCenter, 0f, 95f, 920f, 200f);
            PageButton(sessionGroup.transform, "LeaveButton", "LEAVE SESSION", 26,
                0f, -45f, 420f, 56f,
                delegate
                {
                    LeaveSession(true);
                    status = "Left session. Your save is untouched.";
                    RefreshPage(true);
                });
            PageText(sessionGroup.transform, "SessionNote",
                "Tap BACK, then load your save / play as normal — co-op players\nappear in-world with nameplates.",
                19, cream, TextAnchor.MiddleCenter, 0f, -115f, 900f, 56f);
            sessionGroup.SetActive(false);

            statusLabel = PageText(pageObj.transform, "Status", "", 18, cream,
                TextAnchor.MiddleCenter, 0f, -228f, 960f, 58f);

            // BACK: same gold pill as every main-menu button.
            PageButton(pageObj.transform, "BackButton", "BACK", 24,
                0f, -302f, 340f, 48f, delegate { HidePage(); });

            pageObj.SetActive(false);
        }

        private void RefreshPage(bool force)
        {
            if (!pageBuilt || pageObj == null || !pageObj.activeSelf) return;
            if (force || shownMode != mode)
            {
                shownMode = mode;
                bool planet = mode == Mode.PlanetAndSpace;
                if (modePlanetLabel != null)
                    modePlanetLabel.text =
                        (planet ? "✓ " : "") + "SINGLE PLANET + SPACE\n" +
                        "Everyone stays on the host's planet + its space area";
                if (modeMapLabel != null)
                    modeMapLabel.text =
                        (!planet ? "✓ " : "") + "WHOLE MAP\n" +
                        "Whole galaxy — every player can travel anywhere";
                if (modePlanetButton != null)
                    BeveledButtonStyle.Apply(modePlanetButton,
                        planet ? BeveledButtonStyle.Orange : BeveledButtonStyle.Blue);
                if (modeMapButton != null)
                    BeveledButtonStyle.Apply(modeMapButton,
                        !planet ? BeveledButtonStyle.Orange : BeveledButtonStyle.Blue);
            }
            if (force || shownPublic != publicGame)
            {
                shownPublic = publicGame;
                if (publicLabel != null)
                    publicLabel.text = publicGame
                        ? "✓ PUBLIC GAME — listed for anyone on this Wi-Fi"
                        : "FRIENDS ONLY — join code only, not listed";
            }
            if (force || shownMaxPlayers != maxPlayers)
            {
                shownMaxPlayers = maxPlayers;
                if (maxPlayersLabel != null) maxPlayersLabel.text = maxPlayers.ToString();
            }
            if (force || shownInSession != inSession)
            {
                shownInSession = inSession;
                if (setupGroup != null) setupGroup.SetActive(!inSession);
                if (sessionGroup != null) sessionGroup.SetActive(inSession);
            }
            if (statusLabel != null && statusLabel.text != status)
                statusLabel.text = status;
            if (inSession && sessionInfoLabel != null)
            {
                string info = (isHost ? "HOSTING" : "JOINED") + " — " +
                    (mode == Mode.EntireMap
                        ? "WHOLE MAP (whole galaxy)"
                        : "SINGLE PLANET + SPACE (host's world)") +
                    "\n" + (peers.Count + 1) + "/" + maxPlayers + " players";
                if (isHost && myJoinCode.Length > 0)
                    info += "\nFriends join code: " + myJoinCode;
                foreach (Peer p in peers.Values)
                    info += "\n• " + p.Name + " — world " + p.World +
                            (p.Zone == 1 ? " (space)" : " (planet)");
                if (sessionInfoLabel.text != info) sessionInfoLabel.text = info;
            }
            // Public-games list: rebuild only when it changes.
            string signature = "";
            foreach (PublicGame g in publicGames)
                signature += g.HostName + "|" + g.ModeValue + "|" + g.Players +
                             "/" + g.MaxPlayers + "|" + g.EndPoint + ";";
            if (signature != shownPublicSignature)
            {
                shownPublicSignature = signature;
                if (publicListRoot != null)
                {
                    for (int i = publicListRoot.childCount - 1; i >= 0; i--)
                        Destroy(publicListRoot.GetChild(i).gameObject);
                    int shown = 0;
                    foreach (PublicGame g in publicGames)
                    {
                        if (shown >= 4) break;
                        PublicGame game = g;
                        PageButton(publicListRoot, "PublicGame" + shown,
                            game.HostName + " — " +
                            (game.ModeValue == (int)Mode.EntireMap ? "WHOLE MAP" : "SINGLE PLANET") +
                            " — " + game.Players + "/" + game.MaxPlayers + "  [JOIN]",
                            18, 0f, 72f - shown * 48f, 450f, 44f,
                            delegate { Join(game.EndPoint); RefreshPage(true); });
                        shown++;
                    }
                }
                if (publicEmptyLabel != null)
                    publicEmptyLabel.gameObject.SetActive(publicGames.Count == 0);
            }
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
