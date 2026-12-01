using SushiPanic.Game.Interaction;
using SushiPanic.Game.UI;
using UnityEngine;

namespace SushiPanic.Game.Stations
{
    /// <summary>The sign on a station's roof: tapping it opens the station panel, while tapping the station spawns.</summary>
    public sealed class StationPanelButton : MonoBehaviour, ITappable
    {
        [Tooltip("Index of the station in the rules (Rules Settings > Stations).")]
        [SerializeField, Min(0)] private int _station;
        [SerializeField] private StationPanelView _panel;

        public void OnTapped() => _panel.Open(_station);
    }
}
