using Unity.Netcode;
using UnityEngine;

namespace ChaosFlight
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : NetworkBehaviour
    {
        public NetworkVariable<int> Held0 = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Held1 = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private GameObject[] _heldVisuals = new GameObject[2];
        private CharacterController _cc;

        public override void OnNetworkSpawn()
        {
            _cc = GetComponent<CharacterController>();
            if (IsOwner)
            {
                transform.position = Layout.SpawnPoint + Vector3.right * (OwnerClientId * 0.8f);
            }
            CreateHeldVisuals();
        }

        private void CreateHeldVisuals()
        {
            for (int i = 0; i < 2; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(transform);
                cube.transform.localScale = Vector3.one * 0.3f;
                cube.transform.localPosition = new Vector3(i == 0 ? -0.25f : 0.25f, 1.2f, 0.4f);
                if (cube.TryGetComponent<Collider>(out var c)) Destroy(c);
                _heldVisuals[i] = cube;
            }
        }

        void Update()
        {
            UpdateVisuals();
            if (!IsOwner) return;

            Vector2 moveIn = InputState.Move;
            if (moveIn == Vector2.zero) moveIn = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));

            float tilt = GameState.Instance != null ? GameState.Instance.Tilt.Value : 0;
            Vector3 velocity = new Vector3(moveIn.x * 4f + tilt * 0.2f, 0, moveIn.y * 4f);
            
            _cc.Move(velocity * Time.deltaTime);

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, Layout.CabinXMin, Layout.CabinXMax);
            p.z = Mathf.Clamp(p.z, Layout.CabinZMin, Layout.CabinZMax);
            
            if (Mathf.Abs(p.x) > 0.6f)
            {
                foreach (float rz in Layout.RowsZ)
                {
                    if (Mathf.Abs(p.z - rz) < 0.5f)
                    {
                        float push = (p.x > 0) ? 0.05f : -0.05f;
                        p.x -= push;
                    }
                }
            }
            transform.position = p;

            if (InputState.ConsumeInteract()) InteractServerRpc();
        }

        [ServerRpc]
        private void InteractServerRpc()
        {
            GameState.Instance.ServerInteract(this);
        }

        private void UpdateVisuals()
        {
            SetItemColor(_heldVisuals[0], (ItemType)Held0.Value);
            SetItemColor(_heldVisuals[1], (ItemType)Held1.Value);
        }

        private void SetItemColor(GameObject obj, ItemType type)
        {
            if (type == ItemType.None) { obj.SetActive(false); return; }
            obj.SetActive(true);
            Color c = type switch
            {
                ItemType.Meal => Color.yellow,
                ItemType.Drink => Color.cyan,
                ItemType.Blanket => Color.white,
                ItemType.Extinguisher => Color.red,
                _ => Color.gray
            };
            obj.GetComponent<Renderer>().material.color = c;
        }

    }

    public class ClientNetworkTransform : Unity.Netcode.Components.NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
