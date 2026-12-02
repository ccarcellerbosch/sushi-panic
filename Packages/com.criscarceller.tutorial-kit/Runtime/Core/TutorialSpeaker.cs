using System;
using UnityEngine;

namespace TutorialKit
{
    /// <summary>A character who talks in the tutorial: a name and a portrait beside the dialogue.</summary>
    [Serializable]
    public sealed class TutorialSpeaker
    {
        [SerializeField] private string _name;
        [SerializeField] private Sprite _portrait;

        public TutorialSpeaker(string name, Sprite portrait)
        {
            _name = name;
            _portrait = portrait;
        }

        public string Name => _name;
        public Sprite Portrait => _portrait;
    }
}
