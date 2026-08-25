using UnityEngine;

namespace WWIIFPS
{
    public sealed class AmbientBattleAudio : MonoBehaviour
    {
        private AudioSource wind;
        private AudioSource rain;
        private Transform listenerTarget;
        private float nextDistantGun;

        private void Start()
        {
            listenerTarget = Camera.main != null ? Camera.main.transform : transform;
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = ProceduralCombatAudio.PredawnWind;
            wind.loop = true;
            wind.playOnAwake = false;
            wind.spatialBlend = 0f;
            wind.volume = 0.16f;
            wind.Play();
            rain = gameObject.AddComponent<AudioSource>();
            rain.clip = ProceduralCombatAudio.LightRain;
            rain.loop = true;
            rain.playOnAwake = false;
            rain.spatialBlend = 0f;
            rain.volume = 0.11f;
            rain.Play();
            nextDistantGun = Time.time + Random.Range(8f, 15f);
        }

        private void Update()
        {
            if (Time.time < nextDistantGun)
            {
                return;
            }

            nextDistantGun = Time.time + Random.Range(13f, 27f);
            Vector3 origin = listenerTarget != null ? listenerTarget.position : Vector3.zero;
            Vector2 direction = Random.insideUnitCircle.normalized * Random.Range(70f, 130f);
            Vector3 position = origin + new Vector3(direction.x, Random.Range(12f, 28f), direction.y);
            AudioSource.PlayClipAtPoint(ProceduralCombatAudio.CannonShot, position, Random.Range(0.10f, 0.17f));
        }
    }
}
