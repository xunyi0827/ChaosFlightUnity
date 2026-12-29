using Unity.Netcode;
using Unity.Collections;
using UnityEngine;

namespace ChaosFlight
{
    public struct PassengerData : INetworkSerializable, System.IEquatable<PassengerData>
    {
        public int Need;
        public float Patience;
        public int Mood;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Need);
            serializer.SerializeValue(ref Patience);
            serializer.SerializeValue(ref Mood);
        }

        public bool Equals(PassengerData other) => Need == other.Need && Patience == other.Patience && Mood == other.Mood;
    }

    public class GameState : NetworkBehaviour
    {
        public static GameState Instance { get; private set; }

        public NetworkVariable<int> Score = new NetworkVariable<int>(0);
        public NetworkVariable<GamePhase> Phase = new NetworkVariable<GamePhase>(GamePhase.Lobby);
        public NetworkVariable<EventKind> EventKindVar = new NetworkVariable<EventKind>(EventKind.None);
        public NetworkVariable<int> EventIndex = new NetworkVariable<int>(-1);
        public NetworkVariable<int> EventProgress = new NetworkVariable<int>(0);
        public NetworkVariable<float> TimeLeft = new NetworkVariable<float>(180f);
        public NetworkVariable<float> Tilt = new NetworkVariable<float>(0f);

        public NetworkList<PassengerData> Passengers;

        private float _nextEventTime;
        private float _nextNeedTime;

        void Awake()
        {
            Instance = this;
            Passengers = new NetworkList<PassengerData>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Passengers.Clear();
                for (int i = 0; i < 24; i++)
                    Passengers.Add(new PassengerData { Need = 0, Patience = 0, Mood = 100 });
            }
        }

        public void StartGameServer()
        {
            if (!IsServer) return;
            Score.Value = 0;
            Phase.Value = GamePhase.Playing;
            TimeLeft.Value = 180f;
            _nextEventTime = TimeLeft.Value - 10f;
            _nextNeedTime = TimeLeft.Value - 2f;
            EventKindVar.Value = EventKind.None;
            Tilt.Value = 0;
        }

        void Update()
        {
            if (!IsServer || Phase.Value != GamePhase.Playing) return;

            TimeLeft.Value -= Time.deltaTime;
            if (TimeLeft.Value <= 0)
            {
                Phase.Value = GamePhase.Finished;
                return;
            }

            // Patience decay
            for (int i = 0; i < Passengers.Count; i++)
            {
                if (Passengers[i].Need != (int)NeedType.None)
                {
                    var p = Passengers[i];
                    p.Patience -= Time.deltaTime * 0.05f;
                    if (p.Patience <= 0)
                    {
                        p.Need = (int)NeedType.None;
                        p.Mood = Mathf.Max(0, p.Mood - 50);
                        Score.Value = Mathf.Max(0, Score.Value - 50);
                    }
                    Passengers[i] = p;
                }
            }

            // Spawn needs
            if (TimeLeft.Value < _nextNeedTime)
            {
                int idx = Random.Range(0, 24);
                if (Passengers[idx].Need == (int)NeedType.None)
                {
                    var p = Passengers[idx];
                    p.Need = Random.Range(1, 5); // Meal, Drink, Blanket, Calm
                    p.Patience = 1.0f;
                    Passengers[idx] = p;
                }
                _nextNeedTime = TimeLeft.Value - Random.Range(4f, 8f);
            }

            // Events
            if (TimeLeft.Value < _nextEventTime)
            {
                TriggerEvent();
                _nextEventTime = TimeLeft.Value - Random.Range(20f, 30f);
            }

            if (EventKindVar.Value == EventKind.Turbulence)
            {
                Tilt.Value = Mathf.Sin(Time.time * 2.5f) * 12f;
                if (TimeLeft.Value < _nextEventTime + 15f) { EventKindVar.Value = EventKind.None; Tilt.Value = 0; }
            }
        }

        private void TriggerEvent()
        {
            EventKindVar.Value = (EventKind)Random.Range(1, 5);
            EventIndex.Value = Random.Range(0, 24);
            if (EventKindVar.Value == EventKind.Rowdy)
            {
                var p = Passengers[EventIndex.Value];
                p.Need = (int)NeedType.Calm;
                p.Patience = 1.0f;
                Passengers[EventIndex.Value] = p;
            }
        }

        public void ServerInteract(PlayerController pc)
        {
            if (!IsServer || Phase.Value != GamePhase.Playing) return;
            Vector3 pos = pc.transform.position;

            if (EventKindVar.Value == EventKind.Fire && Vector3.Distance(pos, Layout.GalleyCenter) < 2.5f)
            {
                if (pc.Held0.Value == (int)ItemType.Extinguisher) { pc.Held0.Value = (int)ItemType.None; EventKindVar.Value = EventKind.None; Score.Value += 200; return; }
                if (pc.Held1.Value == (int)ItemType.Extinguisher) { pc.Held1.Value = (int)ItemType.None; EventKindVar.Value = EventKind.None; Score.Value += 200; return; }
            }

            if (EventKindVar.Value == EventKind.Luggage)
            {
                int idx = EventIndex.Value;
                Vector3 seatPos = new Vector3(Layout.SeatsX[idx % 4], 0, Layout.RowsZ[idx / 4]);
                if (Vector3.Distance(pos, seatPos) < 1.8f)
                {
                    EventKindVar.Value = EventKind.None;
                    Score.Value += 150;
                    return;
                }
            }

            if (Vector3.Distance(pos, Layout.MealStation) < 1.5f) GiveItem(pc, ItemType.Meal);
            else if (Vector3.Distance(pos, Layout.DrinkStation) < 1.5f) GiveItem(pc, ItemType.Drink);
            else if (Vector3.Distance(pos, Layout.BlanketStation) < 1.5f) GiveItem(pc, ItemType.Blanket);
            else if (Vector3.Distance(pos, Layout.ExtinguisherStation) < 1.5f) GiveItem(pc, ItemType.Extinguisher);
            else
            {
                for (int i = 0; i < 24; i++)
                {
                    Vector3 seatPos = new Vector3(Layout.SeatsX[i % 4], 0, Layout.RowsZ[i / 4]);
                    if (Vector3.Distance(pos, seatPos) < 1.4f) { TryDeliver(pc, i); break; }
                }
            }
        }

        private void GiveItem(PlayerController pc, ItemType item)
        {
            if (pc.Held0.Value == (int)ItemType.None) pc.Held0.Value = (int)item;
            else if (pc.Held1.Value == (int)ItemType.None) pc.Held1.Value = (int)item;
        }

        private void TryDeliver(PlayerController pc, int idx)
        {
            var p = Passengers[idx];
            if (p.Need == (int)NeedType.None) return;
            bool success = false;
            if (p.Need == (int)NeedType.Calm) success = true;
            else if (pc.Held0.Value == p.Need) { pc.Held0.Value = (int)ItemType.None; success = true; }
            else if (pc.Held1.Value == p.Need) { pc.Held1.Value = (int)ItemType.None; success = true; }

            if (success)
            {
                p.Need = (int)NeedType.None;
                p.Mood = Mathf.Min(100, p.Mood + 10);
                Score.Value += 100;
                Passengers[idx] = p;
            }
        }
    }
}
