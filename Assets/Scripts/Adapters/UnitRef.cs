using UnityEngine;

namespace Dota.Adapters
{
    // Метка id юнита на его GameObject. По ней клик игрока (рейкаст -> коллайдер) находит, в кого попал.
    // Есть на всех юнитах, включая троны, у которых нет UnitBody.
    public sealed class UnitRef : MonoBehaviour
    {
        public int Id;
    }
}
