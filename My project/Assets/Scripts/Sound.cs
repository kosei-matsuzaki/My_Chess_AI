using System;
using UnityEngine;

public class Sound: MonoBehaviour {
    private AudioSource audioSource;
    public AudioClip invalidMoveSound, selfMoveSound, captureSound, castleSound, promoteSound, checkSound, checkmateSound;

    void Start() {
        SoundHelper.InvalidMoveSoundCallback += PlayInvalidMoveSound;
        SoundHelper.SelfMoveSoundCallback += PlaySelfMoveSound;
        SoundHelper.CaptureSoundCallback += PlayCaptureSound;
        SoundHelper.CastleSoundCallback += PlayCastleSound;
        SoundHelper.PromoteSoundCallback += PlayPromoteSound;
        SoundHelper.CheckSoundCallback += PlayCheckSound;
        SoundHelper.CheckmateSoundCallback += PlayCheckmateSound;

        audioSource = GetComponent<AudioSource>();
    }

    void OnDestroy() {
        SoundHelper.InvalidMoveSoundCallback -= PlayInvalidMoveSound;
        SoundHelper.SelfMoveSoundCallback -= PlaySelfMoveSound;
        SoundHelper.CaptureSoundCallback -= PlayCaptureSound;
        SoundHelper.CastleSoundCallback -= PlayCastleSound;
        SoundHelper.PromoteSoundCallback -= PlayPromoteSound;
        SoundHelper.CheckSoundCallback -= PlayCheckSound;
        SoundHelper.CheckmateSoundCallback -= PlayCheckmateSound;
    }

    void PlayInvalidMoveSound() {
        audioSource.PlayOneShot(invalidMoveSound);
    }

    void PlaySelfMoveSound() {
        audioSource.PlayOneShot(selfMoveSound);
    }

    void PlayCaptureSound() {
        audioSource.PlayOneShot(captureSound);
    }

    void PlayCastleSound() {
        audioSource.PlayOneShot(castleSound);
    }

    void PlayPromoteSound() {
        audioSource.PlayOneShot(promoteSound);
    }

    void PlayCheckSound() {
        audioSource.PlayOneShot(checkSound);
    }

    void PlayCheckmateSound() {
        audioSource.PlayOneShot(checkmateSound);
    }


}

public static class SoundHelper
{   
    // 音声コールバック変数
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

    public static void PlaySound(MoveType type) {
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
                PlayCaptureSound();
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

