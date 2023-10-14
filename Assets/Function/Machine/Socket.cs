using System;
using System.Collections;
using Items;
using UnityEngine;
using Vector;

namespace Function.Machine
{
    public class Socket : Polygon {

        public DataVec dat;
        public string type;

        void Start() {
            if (type == "INT")
                DrawRing(Settings.varD1 / 3f, Settings.varD1 / 3f - 1f * Settings.globalScale, 1f, ExprListGC.machThick);
            else if (type == "FLOAT") {



            }
            else if (type == "CHAR") {

            }
        }

        public void DrawSocket(float R1, float R2, float prct, float h) {
            prct = Mathf.Abs(prct);
            int side = Convert.ToInt16(((R1 * 2f * Mathf.PI + 15f * Settings.globalScale) / Settings.globalScale) * prct);

            Vector3[] skinList = new Vector3[side * 2];
            int[] indList = new int[side * 6];
            int[] insInd;
            float alpha = 360f / side;

            for (int ii = 0; ii < side; ii++) {
                skinList[ii] = VectArc(R1, ii * alpha, prct, 0f, 0f, 0f);
                skinList[side * 2 - ii - 1] = VectArc(R2, ii * alpha, prct, 0f, 0f, 0f);

                insInd = new int[3] { ii, side * 2 - ii - 2, side * 2 - ii - 1 };
                insInd.CopyTo(indList, ii * 6);

                insInd = new int[3] { ii, ii + 1, side * 2 - ii - 2 };
                insInd.CopyTo(indList, ii * 6 + 3);

            }

            if (prct == 1f) {
                indList[indList.Length - 1] = side * 2 - 1;
                indList[indList.Length - 2] = 0;
                //indList[indList.Length - 3] = side - 1;

                //indList[indList.Length - 4] = side * 2 - 1;
                indList[indList.Length - 5] = side * 2 - 1;
                //indList[indList.Length - 6] = side - 1;

            }
            else if (indList.Length > 6) {
                int[] truncList = new int[indList.Length - 3];
                for (int zz = 0; zz < truncList.Length; zz++)
                    truncList[zz] = indList[zz];

                indList = truncList;
            }

            if (h == 0f)
                Draw3DPoly(skinList, MirrorIndices(indList, 0));
            else
                Extrude(skinList, indList, h, false);
        }

        public int Check(Trit passTrit) {
            if (passTrit.state == 1)
                StartCoroutine(Discharge(GetComponent<Renderer>(), 20));
            return passTrit.state;
        }

        // ANIMATION Functions;
        public IEnumerator Discharge(Renderer rend, int passCD) {
            rend.material.color = Settings.onColor;

            for (int ii = passCD; ii > 0; ii++) {
                Discharger(rend, (float)(passCD - ii) / passCD);
                // yield return new WaitForFixedUpdate();
                yield return null;
            }

            Discharger(rend, 1f);

        }

        void Discharger(Renderer rend, float derp) {
            rend.material.color = Color.Lerp(rend.material.color, Settings.dimColor, derp);
        }

    }
}
