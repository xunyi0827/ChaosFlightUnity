using UnityEngine;

namespace ChaosFlight
{
    public enum ItemType : byte { None, Meal, Drink, Blanket, Extinguisher }
    public enum NeedType : byte { None, Meal, Drink, Blanket, Calm }
    public enum EventKind : byte { None, Turbulence, Luggage, Fire, Rowdy }
    public enum GamePhase : byte { Lobby, Playing, Finished }

    public static class Layout
    {
        public const float CabinXMin = -3.4f;
        public const float CabinXMax = 3.4f;
        public const float CabinZMin = -9.5f;
        public const float CabinZMax = 10f;
        public const float AisleX = 0f;

        public static readonly float[] RowsZ = { -6f, -3.6f, -1.2f, 1.2f, 3.6f, 6f };
        public static readonly float[] SeatsX = { -2.6f, -1.5f, 1.5f, 2.6f };

        public static readonly Vector3 MealStation = new Vector3(-1.6f, 0, 8.6f);
        public static readonly Vector3 DrinkStation = new Vector3(1.6f, 0, 8.6f);
        public static readonly Vector3 BlanketStation = new Vector3(-2.4f, 0, -8.6f);
        public static readonly Vector3 ExtinguisherStation = new Vector3(2.4f, 0, -8.6f);

        public static readonly Vector3 GalleyCenter = new Vector3(0, 0, 8.6f);
        public static readonly Vector3 SpawnPoint = new Vector3(0, 0, -7.5f);

        public static int GetPassengerIndex(int row, int col) => row * 4 + col;
    }

    public static class InputState
    {
        public static Vector2 Move;
        private static bool _interact;
        public static void SetInteract() => _interact = true;
        public static bool ConsumeInteract()
        {
            bool val = _interact || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            _interact = false;
            return val;
        }
    }
}
