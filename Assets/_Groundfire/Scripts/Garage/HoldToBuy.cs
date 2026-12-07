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
    /// the purchase, so a tap can never double-buy.</summary>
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
        private Action onBuy;
        private Func<bool> canBuy;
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
        /// press).</summary>
        public void BeginHold(HoldToBuyButton button, Action buy, Func<bool> canRepeat, Vector2 position, float maxMovePx)
        {
            if (button == null || buy == null)
            {
                return;
            }
            if (holding)
            {
                return;
            }
            holding = true;
            activeButton = button;
            onBuy = buy;
            canBuy = canRepeat;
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
        /// extra on release. The identity check skips a destroyed
        /// button (Unity-null after the refresh) — the release is
        /// then detected by the controller's own mouse poll, and a
        /// tap that never repeated still buys once.</summary>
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
            if (!hasRepeated && onBuy != null)
            {
                onBuy();
            }
            ClearHold();
        }

        /// <summary>Pointer left the button (dragged off it): the
        /// press is dead, nothing is bought.</summary>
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
            holding = false;
            activeButton = null;
            onBuy = null;
            canBuy = null;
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
            // cannot spam "cannot buy" messages.
            if (canBuy != null && !canBuy())
            {
                ClearHold();
                return;
            }
            if (onBuy != null)
            {
                onBuy();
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
        private Action onBuy;
        private Func<bool> canBuy;
        private Button button;

        public void Setup(HoldToBuyController holdController, Action buy, Func<bool> canRepeat)
        {
            controller = holdController;
            onBuy = buy;
            canBuy = canRepeat;
            button = GetComponent<Button>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (controller == null || onBuy == null)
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
            controller.BeginHold(this, onBuy, canBuy, eventData.position, maxMove);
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
