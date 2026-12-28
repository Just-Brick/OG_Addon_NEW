using Il2Cpp;
using MelonLoader;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using static OG_Addon.Globals;

namespace OG_Addon
{
    public class Coroutines
    {
        public IEnumerator DownloadAndPlayAudio(string url, AudioType audioType, float volume)
        {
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
                    ControllerHelper.audioManager.PlayAudio(audioClip, volume, 1, 0, -1, AudioManager.AudioMixerType.SFX, ConfigData.sfxVolume, Fake3DAudioDistance.Long);
                }
            }

            www.Dispose();
        }

        public IEnumerator LoadSpriteFromURL(string imageUrl, HideFlags hideFlags)
        {
            UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = request.downloadHandler.Cast<DownloadHandlerTexture>().texture;
                texture.filterMode = FilterMode.Point;


                // Create sprite from texture
                Sprite newSprite = Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2()
                );
                newSprite.hideFlags = hideFlags;

                string fileName = Path.GetFileNameWithoutExtension(imageUrl);
                cachedWebSprites.Add(fileName, newSprite);
            }
            else
            {
                Debug.LogError("Failed to download: " + request.error);
            }
        }
    }
}
