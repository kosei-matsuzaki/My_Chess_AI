using System;

public static class Sound
{
    public static event Action InvalidMoveSoundCallback;
    public static event Action SelfMoveSoundCallback;
    public static event Action CaptureSoundCallback;
    public static event Action CastleSoundCallback;
    public static event Action PromoteSoundCallback;
    public static event Action CheckSoundCallback;
    public static event Action CheckmateSoundCallback;

    private static void PlayInvalidMoveSound() {
        InvalidMoveSoundCallback.Invoke();
    }

    private static void PlaySelfMoveSound() {
        SelfMoveSoundCallback.Invoke();
    }

    private static void PlayCaptureSound() {
        CaptureSoundCallback.Invoke();
    }

    private static void PlayCastleSound() {
        CastleSoundCallback.Invoke();
    }

    private static void PlayPromoteSound() {
        PromoteSoundCallback.Invoke();
    }

    private static void PlayCheckSound() {
        CheckSoundCallback.Invoke();
    }

    private static void PlayCheckmateSound() {
        CheckmateSoundCallback.Invoke();
    }

    public static void PlaySound(int type) {
        switch (type) {
            case MoveType.Invalid:
                // PlayInvalidMoveSound();
                break;
            case MoveType.SelfMove:
                PlaySelfMoveSound();
                break;
            case MoveType.Capture:
                PlayCaptureSound();
                break;
            case MoveType.Castle:
                PlayCastleSound();
                break;
            case MoveType.Promote:
                PlayPromoteSound();
                break;
            case MoveType.CaptureAndPromote:
                PlayCastleSound();
                break;
            case MoveType.DoublePawn:
                PlaySelfMoveSound();
                break;
            case MoveType.Enpassant:
                PlayCaptureSound();
                break;
            case MoveType.Check:
                PlayCheckSound();
                break;
            case MoveType.Checkmate:
                PlayCheckmateSound();
                break;
        }
    }
}