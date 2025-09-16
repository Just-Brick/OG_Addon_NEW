using Il2Cpp;
using MelonLoader;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using static OG_Addon.Globals;

namespace OG_Addon
{
    public class Coroutines
    {
        public IEnumerator DownloadAndPlayAudio(string url, AudioType audioType)
        {
            //UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(new Il2CppSystem.Uri(url), audioType); // Убедитесь, что используете правильный AudioType
            UnityWebRequest www = UnityWebRequest.Get(url);
            yield return www.SendWebRequest();

            //while (www.isDone) { }

            if (www.isNetworkError || www.isHttpError)
            {
                MelonLogger.Error("AudioStreamDownloadFail: " + www.error);

            }
            else
            {
                if (!cachedAudio.ContainsKey(url))
                {
                    AudioClip audioClip = WebRequestWWW.InternalCreateAudioClipUsingDH(www.downloadHandler, www.url, true, false, audioType);
                    cachedAudio.Add(url, audioClip);
                    MelonLogger.Msg("Audio download success!");
                    ControllerHelper.audioManager.PlayAudio(audioClip, ControllerHelper.audioManager.musicVolume, 1, 0, -1, AudioManager.AudioMixerType.SFX, 100, Fake3DAudioDistance.Long);
                }
            }

            // Освобождаем ресурсы
            www.Dispose();
        }
    }
}
