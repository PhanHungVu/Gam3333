using UnityEngine;

// A presentation piece owned by the stone quest board (terrain, mission miniature, progress track).
// Remembers its board, follows the board's reduced-motion setting, and asks the board to recover
// its own state if the piece is disabled and later re-enabled mid-sequence.
public abstract class BoardPiece : MonoBehaviour
{
    protected PreMissionStoneBoard board;
    bool wasDisabled;

    protected bool ReducedMotion => board != null && board.Motion != null && board.Motion.Feedback != null && board.Motion.Feedback.ReducedMotion;

    protected virtual void OnDisable() { wasDisabled = true; board?.RecoverOwner(); }
    protected virtual void OnEnable() { if (wasDisabled) { wasDisabled = false; board?.RecoverOwner(); } }
}
