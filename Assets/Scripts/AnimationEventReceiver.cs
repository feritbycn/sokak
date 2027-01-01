using System;
using UnityEngine;

namespace StreetKings
{
    /// <summary>FBX kliplerine gömülü Animation Event'leri alır. Kurulum aracı olayları ClipLibrary zamanlarına yazar.</summary>
    public class AnimationEventReceiver : MonoBehaviour
    {
        public event Action<string, int> BallContact; public event Action<string> Phase; public event Action<bool> FootPlant; public event Action<string> Hit;
        // olay: stringParameter = klip adı, intParameter = temas sırası
        public void OnBallContact(AnimationEvent e) { if (BallContact != null) BallContact(e.stringParameter, e.intParameter); }
        public void OnFootPlant(AnimationEvent e) { if (e.animatorClipInfo.weight > .5f && FootPlant != null) FootPlant(e.intParameter == 1); }
        public void OnPhase(AnimationEvent e) { if (Phase != null) Phase(e.stringParameter); }
        public void OnHit(AnimationEvent e) { if (Hit != null) Hit(e.stringParameter); }
    }
}
