using UnityEngine;

namespace ChaosFlight
{
    public class PassengerView : MonoBehaviour
    {
        private TextMesh _bubbleText;
        private Transform _patienceBar;
        private Renderer _patienceRenderer;
        private Transform _body;
        private int _index;
        
        private float _bobOffset;
        private Vector3 _startPos;

        public void Init(int index)
        {
            _index = index;
            _startPos = transform.localPosition;
            _bobOffset = Random.value * Mathf.PI * 2;

            // Simple low-poly passenger: Cube body + Sphere head
            var bodyObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bodyObj.transform.SetParent(transform, false);
            bodyObj.transform.localScale = new Vector3(0.6f, 0.7f, 0.5f);
            bodyObj.transform.localPosition = new Vector3(0, 0.35f, 0);
            _body = bodyObj.transform;

            var headObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            headObj.transform.SetParent(transform, false);
            headObj.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            headObj.transform.localPosition = new Vector3(0, 0.9f, 0);

            // Deterministic colors
            Random.InitState(index);
            Color skin = new Color(Random.Range(0.6f, 1f), Random.Range(0.4f, 0.8f), Random.Range(0.3f, 0.6f));
            Color shirt = new Color(Random.value, Random.value, Random.value);
            bodyObj.GetComponent<Renderer>().material.color = shirt;
            headObj.GetComponent<Renderer>().material.color = skin;

            // UI Bubble
            var bubbleObj = new GameObject("Bubble");
            bubbleObj.transform.SetParent(transform, false);
            bubbleObj.transform.localPosition = new Vector3(0, 1.5f, 0);
            _bubbleText = bubbleObj.AddComponent<TextMesh>();
            _bubbleText.characterSize = 0.1f;
            _bubbleText.fontSize = 50;
            _bubbleText.anchor = TextAnchor.MiddleCenter;
            _bubbleText.alignment = TextAlignment.Center;
            _bubbleText.color = Color.black;

            // Patience Bar
            var barBg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            barBg.transform.SetParent(transform, false);
            barBg.transform.localPosition = new Vector3(0, 1.2f, 0);
            barBg.transform.localScale = new Vector3(0.6f, 0.1f, 1);
            barBg.GetComponent<Renderer>().material.color = Color.gray;
            Destroy(barBg.GetComponent<Collider>());

            var barForeground = GameObject.CreatePrimitive(PrimitiveType.Quad);
            barForeground.transform.SetParent(transform, false);
            barForeground.transform.localPosition = new Vector3(0, 1.2f, -0.01f);
            barForeground.transform.localScale = new Vector3(0.6f, 0.1f, 1);
            _patienceBar = barForeground.transform;
            _patienceRenderer = barForeground.GetComponent<Renderer>();
            _patienceRenderer.material.color = Color.green;
            Destroy(barForeground.GetComponent<Collider>());
        }

        public void UpdateVisual(int need, float patience, int mood, bool eventTarget)
        {
            string txt = "";
            if (eventTarget) txt = "!";
            else
            {
                switch ((NeedType)need)
                {
                    case NeedType.Meal: txt = "MEAL"; break;
                    case NeedType.Drink: txt = "DRINK"; break;
                    case NeedType.Blanket: txt = "BLANKET"; break;
                    case NeedType.Calm: txt = "CALM"; break;
                }
            }
            _bubbleText.text = txt;

            float p = Mathf.Clamp01(patience);
            _patienceBar.localScale = new Vector3(0.6f * p, 0.1f, 1);
            _patienceRenderer.material.color = Color.Lerp(Color.red, Color.green, p);
            
            bool showing = need != (int)NeedType.None || eventTarget;
            _bubbleText.gameObject.SetActive(showing);
            _patienceBar.gameObject.SetActive(showing && !eventTarget);
        }

        private void Update()
        {
            float bob = Mathf.Sin(Time.time * 2f + _bobOffset) * 0.05f;
            _body.parent.localPosition = _startPos + Vector3.up * bob;

            if (_bubbleText.gameObject.activeSelf && _patienceBar.localScale.x < 0.2f)
            {
                float shake = Mathf.Sin(Time.time * 20f) * 0.05f;
                _body.parent.localPosition += Vector3.right * shake;
            }
        }
    }
}
