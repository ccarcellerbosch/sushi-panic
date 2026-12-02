using UnityEngine;

namespace TutorialKit
{
    /// <summary>A world point the game works out itself, such as the cell of a dish that moves; see <see cref="WorldTarget"/>.</summary>
    public delegate bool WorldPointSource(out Vector3 worldPoint);
}
