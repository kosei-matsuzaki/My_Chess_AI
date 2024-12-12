using System;
using UnityEngine;

public class Sound: MonoBehaviour 
{
    private AudioSource audioSource;
    public AudioClip invalidMoveSound, selfMoveSound, captureSound, castleSound, promoteSound, checkSound, checkmateSound;

    void Start() 
    {
        SoundHelper.InvalidMoveSoundCallback += PlayInvalidMoveSound;
        SoundHelper.SelfMoveSoundCallback += PlaySelfMoveSound;
        SoundHelper.CaptureSoundCallback += PlayCaptureSound;
        SoundHelper.CastleSoundCallback += PlayCastleSound;
        SoundHelper.PromoteSoundCallback += PlayPromoteSound;

        audioSource = GetComponent<AudioSource>();
    }

    void OnDestroy() 
    {
        SoundHelper.InvalidMoveSoundCallback -= PlayInvalidMoveSound;
        SoundHelper.SelfMoveSoundCallback -= PlaySelfMoveSound;
        SoundHelper.CaptureSoundCallback -= PlayCaptureSound;
        SoundHelper.CastleSoundCallback -= PlayCastleSound;
        SoundHelper.PromoteSoundCallback -= PlayPromoteSound;
    }

    void PlayInvalidMoveSound() 
    {
        audioSource.PlayOneShot(invalidMoveSound);
    }

    void PlaySelfMoveSound() 
    {
        audioSource.PlayOneShot(selfMoveSound);
    }

    void PlayCaptureSound() 
    {
        audioSource.PlayOneShot(captureSound);
    }

    void PlayCastleSound() 
    {
        audioSource.PlayOneShot(castleSound);
    }

    void PlayPromoteSound() 
    {
        audioSource.PlayOneShot(promoteSound);
    }

    void PlayCheckSound() 
    {
        audioSource.PlayOneShot(checkSound);
    }

    void PlayCheckmateSound() 
    {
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

    private static void PlayInvalidMoveSound() 
    {
        InvalidMoveSoundCallback.Invoke();
    }

    private static void PlaySelfMoveSound() 
    {
        SelfMoveSoundCallback.Invoke();
    }

    private static void PlayCaptureSound() 
    {
        CaptureSoundCallback.Invoke();
    }

    private static void PlayCastleSound() 
    {
        CastleSoundCallback.Invoke();
    }

    private static void PlayPromoteSound() 
    {
        PromoteSoundCallback.Invoke();
    }

    public static void PlaySound(int type) 
    {
        switch (type) 
        {
            case Move.CaptureFlag:
            case Move.EnPassantCaptureFlag:
            case Move.PromoteToBishopFlag | Move.CaptureFlag:
            case Move.PromoteToKnightFlag | Move.CaptureFlag:
            case Move.PromoteToRookFlag | Move.CaptureFlag:
            case Move.PromoteToQueenFlag | Move.CaptureFlag:
                PlayCaptureSound();
                break;
            case Move.CastleFlag:
                PlayCastleSound();
                break;
            case Move.PromoteToBishopFlag:
            case Move.PromoteToKnightFlag:
            case Move.PromoteToRookFlag:
            case Move.PromoteToQueenFlag:
                PlayPromoteSound();
                break;
            default:
                PlaySelfMoveSound();
                break;
        }
    }
}

