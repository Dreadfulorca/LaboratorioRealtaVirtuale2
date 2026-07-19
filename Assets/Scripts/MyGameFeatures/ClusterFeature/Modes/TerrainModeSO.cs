using UnityEngine;

namespace Purosangue
{
    // ScriptableObject for a configurable driving mode.
    [CreateAssetMenu(menuName = "Purosangue/Terrain Mode", fileName = "Mode_")]
    public class TerrainModeSO : ScriptableObject
    {
        public string modeName = "MODE";
        public Color accent = Color.white;
        public Sprite icon;

        [Header("Driving Response")]
        [Min(0f)] public float throttleResponse = 1f;
        [Min(0f)] public float brakePower = 1f;
        [Min(0f)] public float steeringResponse = 1f;
        [Min(0f)] public float rpmResponse = 1f;

        [Header("Electronic Controls")]
        [Range(0f, 1f)] public float stabilityAssist = 0.5f;
        public bool escEnabled = true;
    }
}
