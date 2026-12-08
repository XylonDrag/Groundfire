using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>2026-12-07 (Jesse, build #233): press-and-hold to buy.
    /// A tap on a purchase button buys exactly one (as before); holding
    /// it repeats the purchase while held. Timing: first repeat 0.5 s
    /// after press, then one repeat per 0.12 s (fixed rate, no
    /// acceleration — predictable). Each repeat is one full purchase
    /// through the existing buy path (price charged, item fitted /
    /// cargoed, UI refreshed). Repeating stops at once when the finger
    /// lifts, the pointer drags far enough to scroll the list, the
    /// garage closes, or the buy path can no longer buy (no credits,
    /// cargo full) — the repeat gate is checked before every repeat,
    /// so a stopped hold never calls the buy action and cannot spam
    /// "cannot buy" messages.
    ///
    /// Why two pieces: every purchase rebuilds the tab (RefreshTab
    /// destroys the row — and its button — synchronously, via
    /// ClearContent + DestroyImmediate), so a hold component on the
    /// button itself would die with the first purchase. The trigger
    /// (HoldToBuyButton, on the button) only reports press / release /
    /// pointer-exit; the controller lives on the garage root
    /// (DontDestroyOnLoad) and owns the timing, polling the finger
    /// state itself, so the release is still seen after the refresh.
    /// Build #236: ownership is a COUNT, so the hold keeps buying
    /// copies of a weapon / turret / equipment item while the player
    /// can afford them — the repeat gate is credits-only for those
    /// rows (see GarageUI), not "already owned". The controller
    /// tracks the press with a plain bool (holding), NOT the button
    /// reference: the button is destroyed by the first purchase's
    /// refresh, and a null-button gate would kill the hold after one
    /// repeat (the #233 flaw — a hold on a rebuilt button bought
    /// exactly once). Same tap-vs-drag rule as the chips
    /// (ChipTapHandler, build #33) and the save picker (#220): a drag
    /// past 24 px × canvas scaleFactor scrolls and buys nothing. The
    /// button's onClick keeps only the click SFX; the trigger owns
    /// the purchase, so a tap can never double-buy.
    ///
    /// Build #238 (Jesse's video, 2026-12-07): a hold bought ~1
    /// per 3–5 s on device, not ~8 per second. Proven cause: every
    /// repeat ran the FULL purchase path — a whole-save read +
    /// pretty-JSON serialize + file write + PlayerPrefs save
    /// (PersistWeapons / PersistEquipment) AND a full tab rebuild
    /// (~130 rows destroyed and recreated, then two forced layout
    /// passes over the whole canvas). That synchronous work takes
    /// seconds on device, and the repeat timer cannot compensate: a
    /// repeat fires from Update, one per frame, and the buy blocks
    /// the main thread, so the buy rate is 1 / (per-buy cost).
    /// So the tap and the repeat are now DIFFERENT actions: a tap
    /// runs the full buy (save + refresh, exactly as before); a
    /// repeat runs the QUIET buy (store update + live row/credits
    /// refresh only — no save, no tab rebuild); and when a hold
    /// that repeated ends, the controller calls onFlush ONCE, which
    /// saves and rebuilds the tab (GarageUI.FlushHoldBuys). A hold
    /// that never repeated flushes nothing — a tap's full buy
    /// already saved and refreshed.</summary>
    public class HoldToBuyController : MonoBehaviour
    {
        /// <summary>Hold this long before the first repeat purchase.</summary>
        public const float InitialDelaySec = 0.5f;

        /// <summary>One repeat purchase per interval while held.</summary>
        public const float RepeatIntervalSec = 0.12f;

        /// <summary>Tap-vs-drag distance in screen px, × canvas
        /// scaleFactor (density-aware, #220).</summary>
        public const float TapMaxMovePx = 24f;

        private HoldToBuyButton activeButton;
        /// <summary>Tap action: the FULL buy (save + refresh), run
        /// once on release when the press never repeated. Build
        /// #238: the tap keeps the exact behaviour it always had.</summary>
        private Action onTapBuy;
        /// <summary>Repeat action: the QUIET buy (store update +
        /// live row/credits refresh only — no save, no tab rebuild),
        /// run once per interval while held. Build #238.</summary>
        private Action onRepeatBuy;
        private Func<bool> canBuy;
        /// <summary>Hold-end flush: saves once and rebuilds the tab
        /// once, run when a hold that repeated ends (any path).
        /// Build #238.</summary>
        private Action onFlush;
        private Vector2 downPos;
        private float downTime;
        private float nextRepeatTime;
        private float tapMaxMovePx;
        private bool hasRepeated;

        /// <summary>True while a press is being tracked. Build #236:
        /// a plain bool, NOT the button reference — the button is
        /// destroyed by the first purchase's refresh, so gating on
        /// it would kill the hold after one repeat.</summary>
        private bool holding;

        /// <summary>True while a press is being tracked.</summary>
        public bool IsHolding
        {
            get { return holding; }
        }

        /// <summary>Starts tracking a press. A second finger while a
        /// hold is running is ignored (it never replaces the first
        /// press). tapBuy runs once on release when the press never
        /// repeated (the full buy, exactly as before); repeatBuy
        /// runs once per interval while held (the quiet buy, build
        /// #238); onFlush runs once when a hold that repeated ends,
        /// on every end path (release, drag, broke, garage close).
        /// A hold that never repeated flushes nothing.</summary>
        public void BeginHold(HoldToBuyButton button, Action tapBuy, Action repeatBuy, Func<bool> canRepeat, Action onFlush, Vector2 position, float maxMovePx)
        {
            if (button == null || tapBuy == null || repeatBuy == null)
            {
                return;
            }
            if (holding)
            {
                return;
            }
            holding = true;
            activeButton = button;
            onTapBuy = tapBuy;
            onRepeatBuy = repeatBuy;
            canBuy = canRepeat;
            this.onFlush = onFlush;
            downPos = position;
            downTime = Time.unscaledTime;
            nextRepeatTime = downTime + InitialDelaySec;
            tapMaxMovePx = maxMovePx;
            hasRepeated = false;
        }

        /// <summary>Finger lifted: a quick tap (released before the
        /// first repeat, without dragging) buys exactly once — the
        /// same call the plain onClick used to make, so the buy path
        /// itself reports "cannot buy" when it cannot (tap behaviour
        /// unchanged). A hold that already repeated buys nothing
        /// extra on release — its purchases are saved and shown by
        /// the flush in ClearHold. The identity check skips a
        /// destroyed button (Unity-null after the refresh) — the
        /// release is then detected by the controller's own mouse
        /// poll, and a tap that never repeated still buys once.</summary>
        public void EndHold(HoldToBuyButton button)
        {
            if (!holding)
            {
                return;
            }
            if (activeButton != null && activeButton != button)
            {
                return;
            }
            if (!hasRepeated && onTapBuy != null)
            {
                onTapBuy();
            }
            ClearHold();
        }

        /// <summary>Pointer left the button (dragged off it): the
        /// press is dead, nothing is bought. A hold that already
        /// repeated still flushes (its purchases are saved and
        /// shown by ClearHold).</summary>
        public void CancelHold(HoldToBuyButton button)
        {
            if (!holding)
            {
                return;
            }
            if (activeButton != null && activeButton != button)
            {
                return;
            }
            ClearHold();
        }

        private void OnDisable()
        {
            ClearHold();
        }

        private void ClearHold()
        {
            // Build #238: a hold that repeated leaves unsaved,
            // unrefreshed purchases behind (the quiet buys skipped
            // both on purpose) — flush exactly once here, on every
            // end path (release, drag, broke, garage close,
            // disable). A hold that never repeated flushes nothing:
            // its tap buy already saved and refreshed. The flush
            // runs inside a try/catch because this can fire during
            // teardown (OnDisable / garage close), where the UI may
            // be partly torn down — a failed flush must never break
            // the hold teardown itself.
            if (hasRepeated && onFlush != null)
            {
                try
                {
                    onFlush();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[HoldToBuy] Hold flush failed: " + e.Message);
                }
            }
            holding = false;
            activeButton = null;
            onTapBuy = null;
            onRepeatBuy = null;
            canBuy = null;
            onFlush = null;
            hasRepeated = false;
        }

        private void Update()
        {
            if (!holding)
            {
                return;
            }
            // The garage closing must never leave a hold running:
            // the trigger is under the deactivated canvas and cannot
            // report the release itself, so the controller stops here.
            if (!GarageUI.GarageOpen)
            {
                ClearHold();
                return;
            }
            // The press's button is rebuilt (and its trigger
            // destroyed) by every purchase — the finger state is
            // polled here, not from the trigger, so the release is
            // still seen after the refresh. (Build #236: the hold
            // itself survives the refresh too — it is tracked by
            // the holding flag, not the button reference, so a hold
            // on a rebuilt button keeps buying copies while the
            // repeat gate stays true. The persistent trading-bar
            // button is the one case whose button is never rebuilt.)
            if (!Input.GetMouseButton(0))
            {
                EndHold(activeButton);
                return;
            }
            // A drag that scrolls the list cancels the hold: nothing
            // is bought, and the list scrolls as before.
            Vector2 pointerPos = Input.mousePosition;
            if (Vector2.Distance(pointerPos, downPos) > tapMaxMovePx)
            {
                ClearHold();
                return;
            }
            float now = Time.unscaledTime;
            if (now < nextRepeatTime)
            {
                return;
            }
            // Repeat gate: the buy path itself decides whether
            // another purchase is possible (credits, cargo room —
            // build #236: ownership is a count, so "already owned"
            // no longer stops a repeat). A false answer ends this
            // press quietly — the buy action is never called, so it
            // cannot spam "cannot buy" messages. Build #238: the
            // repeat runs the QUIET buy (no save, no tab rebuild),
            // so it stays at the designed 0.12 s rate; the flush in
            // ClearHold saves and rebuilds once when the hold ends.
            if (canBuy != null && !canBuy())
            {
                ClearHold();
                return;
            }
            if (onRepeatBuy != null)
            {
                onRepeatBuy();
                AudioManager.PlayClick();
            }
            hasRepeated = true;
            nextRepeatTime = now + RepeatIntervalSec;
        }
    }

    /// <summary>2026-12-07 (Jesse, build #233): the per-button half of
    /// press-and-hold to buy. Attach to a purchase button (see
    /// GarageUI.AttachHoldToBuy); it only reports press / release /
    /// pointer-exit to the controller, which owns the timing. A
    /// disabled button never arms (today's onClick cannot fire on
    /// one either), so a greyed-out BUY stays dead even if held.</summary>
    public class HoldToBuyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private HoldToBuyController controller;
        private Action onTapBuy;
        private Action onRepeatBuy;
        private Func<bool> canBuy;
        private Action onFlush;
        private Button button;

        public void Setup(HoldToBuyController holdController, Action tapBuy, Action repeatBuy, Func<bool> canRepeat, Action onFlush)
        {
            controller = holdController;
            onTapBuy = tapBuy;
            onRepeatBuy = repeatBuy;
            canBuy = canRepeat;
            this.onFlush = onFlush;
            button = GetComponent<Button>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (controller == null || onTapBuy == null || onRepeatBuy == null)
            {
                return;
            }
            if (button != null && !button.interactable)
            {
                return;
            }
            // Density-aware tap-vs-drag distance (#220): the same
            // 24 px × canvas scaleFactor the save picker uses.
            float maxMove = HoldToBuyController.TapMaxMovePx;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null && canvas.scaleFactor > 0f)
            {
                maxMove = HoldToBuyController.TapMaxMovePx * canvas.scaleFactor;
            }
            controller.BeginHold(this, onTapBuy, onRepeatBuy, canBuy, onFlush, eventData.position, maxMove);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (controller != null)
            {
                controller.EndHold(this);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (controller != null)
            {
                controller.CancelHold(this);
            }
        }
    }
}
