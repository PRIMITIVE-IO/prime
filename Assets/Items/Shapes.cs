using Function.Machine;
using UnityEngine;

namespace Items
{
    public static class Shapes
    {
        // regular polygons;
        public static Polygon cylinder;
        public static Polygon tri;
        public static Polygon quad;
        public static Polygon hex;

        public static GameObject Circ;
        public static GameObject BackTwo;
        public static GameObject CompBack;
        public static GameObject CallBack;

        public static void InitShapes(PrimeEnv primeEnv)
        {
            cylinder = Items.NewPoly(false);
            cylinder.DrawCirc(1f, 1f, 1f);
            cylinder.gameObject.SetActive(false);
            cylinder.transform.SetParent(primeEnv.primitiveContainer.transform, false);

            tri = Items.NewPoly(false);
            tri.DrawRegPoly(1f, 3, 0f, 1f);
            tri.gameObject.SetActive(false);
            tri.transform.SetParent(primeEnv.primitiveContainer.transform, false);

            quad = Items.NewPoly(false);
            quad.DrawRegPoly(1f / Mathf.Sqrt(2f), 4, Mathf.PI * .25f, 1f);
            quad.gameObject.SetActive(false);
            quad.transform.SetParent(primeEnv.primitiveContainer.transform, false);

            hex = Items.NewPoly(false);
            hex.DrawRegPoly(1f, 6, Mathf.PI / 6f, 1f);
            hex.gameObject.SetActive(false);
            hex.transform.SetParent(primeEnv.primitiveContainer.transform, false);
        }

        public static void InitBacks(PrimeEnv primeEnv)
        {
            Back tempBack;

            Circ = new GameObject();
            tempBack = Circ.AddComponent<Back>();
            tempBack.DrawBackCirc(Circ);
            Circ.transform.SetParent(primeEnv.primitiveContainer.transform, false);
            AddBounds(tempBack);
            Circ.SetActive(false);

            BackTwo = new GameObject();
            tempBack = BackTwo.AddComponent<Back>();
            tempBack.DrawBackTwo(BackTwo);
            BackTwo.transform.SetParent(primeEnv.primitiveContainer.transform, false);
            AddBounds(tempBack);
            BackTwo.SetActive(false);

            CompBack = new GameObject();
            tempBack = CompBack.AddComponent<Back>();
            tempBack.DrawCompBack(CompBack);
            CompBack.transform.SetParent(primeEnv.primitiveContainer.transform, false);
            AddBounds(tempBack);
            CompBack.SetActive(false);

            CallBack = new GameObject();
            tempBack = CallBack.AddComponent<Back>();
            tempBack.DrawCallBack(CallBack);
            CallBack.transform.SetParent(primeEnv.primitiveContainer.transform, false);
            AddBounds(tempBack);
            CallBack.SetActive(false);
        }

        static void AddBounds(Back passBack)
        {
            BoundingBox bb = Items.NewBoundingBox();
            passBack.boundingBox = bb;
            bb.transform.SetParent(passBack.transform, false);
            Bounds bounds = passBack.GetBounds();
            bb.SetSize(bounds.center, new Vector3(bounds.size.x, 2f * Settings.globalScale, bounds.size.z));
        }
    }
}