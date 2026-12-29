using UnityEngine;
using System.Collections.Generic;

namespace ChaosFlight
{
    public struct CabinRefs
    {
        public Transform CabinRoot;
        public List<PassengerView> Passengers;
        public GameObject FireObj;
        public GameObject LuggageObj;
    }

    public static class CabinBuilder
    {
        public static CabinRefs Build()
        {
            var root = new GameObject("CabinRoot").transform;
            var refs = new CabinRefs { CabinRoot = root, Passengers = new List<PassengerView>() };

            // Floor & Carpet
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root);
            floor.transform.localScale = new Vector3(7, 0.1f, 20);
            floor.transform.localPosition = new Vector3(0, -0.05f, 0.25f);
            floor.GetComponent<Renderer>().material.color = new Color(0.2f, 0.2f, 0.2f);

            var aisle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            aisle.name = "Aisle";
            aisle.transform.SetParent(root);
            aisle.transform.localScale = new Vector3(1.2f, 0.02f, 20);
            aisle.transform.localPosition = new Vector3(0, 0.01f, 0.25f);
            aisle.GetComponent<Renderer>().material.color = new Color(0.1f, 0.1f, 0.3f);

            // Walls
            BuildWall(root, -3.5f, true);
            BuildWall(root, 3.5f, false);

            // Stations
            CreateStation(root, Layout.MealStation, "MEAL", Color.yellow);
            CreateStation(root, Layout.DrinkStation, "DRINK", Color.cyan);
            CreateStation(root, Layout.BlanketStation, "BLANKET", Color.magenta);
            CreateStation(root, Layout.ExtinguisherStation, "FIRE\nEXT", Color.red);

            // Cockpit Hint
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "CockpitDoor";
            door.transform.SetParent(root);
            door.transform.localScale = new Vector3(1.5f, 2.5f, 0.1f);
            door.transform.localPosition = new Vector3(0, 1.25f, 10f);
            door.GetComponent<Renderer>().material.color = Color.gray;

            // Passengers & Seats
            for (int r = 0; r < Layout.RowsZ.Length; r++)
            {
                for (int c = 0; c < Layout.SeatsX.Length; c++)
                {
                    Vector3 pos = new Vector3(Layout.SeatsX[c], 0, Layout.RowsZ[r]);
                    
                    var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    seat.name = $"Seat_{r}_{c}";
                    seat.transform.SetParent(root);
                    seat.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
                    seat.transform.localPosition = pos + Vector3.up * 0.25f;
                    seat.GetComponent<Renderer>().material.color = new Color(0.3f, 0.3f, 0.4f);

                    var pObj = new GameObject($"Passenger_{r}_{c}");
                    pObj.transform.SetParent(root);
                    pObj.transform.localPosition = pos;
                    var view = pObj.AddComponent<PassengerView>();
                    view.Init(Layout.GetPassengerIndex(r, c));
                    refs.Passengers.Add(view);
                }
            }

            // Fire and Luggage placeholders
            refs.FireObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            refs.FireObj.name = "FireEvent";
            refs.FireObj.transform.SetParent(root);
            refs.FireObj.transform.localPosition = Layout.GalleyCenter + Vector3.up * 0.5f;
            refs.FireObj.GetComponent<Renderer>().material.color = Color.red;
            refs.FireObj.SetActive(false);

            refs.LuggageObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            refs.LuggageObj.name = "LuggageEvent";
            refs.LuggageObj.transform.SetParent(root);
            refs.LuggageObj.transform.localScale = Vector3.one * 0.5f;
            refs.LuggageObj.GetComponent<Renderer>().material.color = new Color(0.4f, 0.2f, 0.1f);
            refs.LuggageObj.SetActive(false);

            // Lighting
            var dl = new GameObject("Directional Light").AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.transform.rotation = Quaternion.Euler(50, -30, 0);
            dl.intensity = 0.8f;
            RenderSettings.ambientLight = new Color(0.3f, 0.3f, 0.4f);

            // Skybox / Outside
            var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sky.name = "Sky";
            sky.transform.localScale = -Vector3.one * 100;
            sky.GetComponent<Renderer>().material.color = new Color(0.4f, 0.6f, 1f);
            Object.Destroy(sky.GetComponent<Collider>());

            for (int i = 0; i < 20; i++)
            {
                var cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cloud.transform.position = new Vector3(Random.Range(-50, 50), Random.Range(5, 20), Random.Range(-50, 50));
                cloud.transform.localScale = new Vector3(Random.Range(5, 15), Random.Range(2, 5), Random.Range(5, 10));
                cloud.GetComponent<Renderer>().material.color = Color.white;
                Object.Destroy(cloud.GetComponent<Collider>());
            }

            return refs;
        }

        private static void BuildWall(Transform root, float x, bool left)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(root);
            wall.transform.localScale = new Vector3(0.1f, 1.2f, 20);
            wall.transform.localPosition = new Vector3(x, 0.6f, 0.25f);
            wall.GetComponent<Renderer>().material.color = Color.white;

            // Window frames (just cutouts or colored quads)
            for (float z = -8; z <= 8; z += 3)
            {
                var win = GameObject.CreatePrimitive(PrimitiveType.Quad);
                win.transform.SetParent(root);
                win.transform.localPosition = new Vector3(x + (left ? 0.06f : -0.06f), 0.8f, z);
                win.transform.localRotation = Quaternion.Euler(0, left ? 90 : -90, 0);
                win.transform.localScale = new Vector2(1, 0.6f);
                win.GetComponent<Renderer>().material.color = new Color(0.7f, 0.9f, 1f);
                Object.Destroy(win.GetComponent<Collider>());
            }

            // Overhead bins
            var bin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bin.transform.SetParent(root);
            bin.transform.localScale = new Vector3(1.2f, 0.5f, 20);
            bin.transform.localPosition = new Vector3(x + (left ? 0.6f : -0.6f), 2.2f, 0.25f);
            bin.GetComponent<Renderer>().material.color = new Color(0.9f, 0.9f, 0.9f);
        }

        private static void CreateStation(Transform root, Vector3 pos, string label, Color color)
        {
            var station = GameObject.CreatePrimitive(PrimitiveType.Cube);
            station.transform.SetParent(root);
            station.transform.localScale = new Vector3(1, 0.8f, 1);
            station.transform.localPosition = pos + Vector3.up * 0.4f;
            station.GetComponent<Renderer>().material.color = color;

            var txtObj = new GameObject("Label");
            txtObj.transform.SetParent(station.transform);
            txtObj.transform.localPosition = new Vector3(0, 0.6f, 0);
            var tm = txtObj.AddComponent<TextMesh>();
            tm.text = label;
            tm.characterSize = 0.1f;
            tm.fontSize = 40;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.black;
        }
    }
}
