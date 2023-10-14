using System;
using System.Collections;
using Items;
using UnityEngine;
using Vector;

namespace Function.Machine
{
    public class Set : MonoBehaviour {

        // Persistent Objects
        public AddGC parent;
        public Carry carry;
        public Polygon ring1;
        public Polygon arrow;

        // Adding Vars;
        public DataVec data2;

        // INIT Functions;
        void Awake() {
            if (transform.childCount != 0)
                return;

            float varD1 = Settings.varD1;
            // ();
            ring1 = Items.Items.NewSocket();
            ring1.transform.SetParent(transform, false);
            ring1.transform.Translate(Vector3.back * varD1);

            // <=( ;
            float prct2 = 11f / 36f;
            int side2 = Convert.ToInt16(36f * prct2);

            Vector3[] skinList = new Vector3[5 + side2];
            float arrW = 4f * Settings.globalScale;
            skinList[0] = Vector3.zero;
            skinList[1] = new Vector3(arrW, 0f, -arrW);
            skinList[2] = new Vector3(arrW, 0f, -varD1 * .7f);

            arrow = Items.Items.NewPoly(false);
            for (int ii = side2 - 1; ii >= 0; ii--)
                skinList[2 + side2 - ii] = arrow.VectArc(varD1 / 3f, ii * 360f / side2, prct2, -prct2 * .5f * 360f + 360f / side2 * .5f * .5f, 0f, -varD1);
            skinList[3 + side2] = new Vector3(-arrW, 0f, -varD1 * .7f);
            skinList[4 + side2] = new Vector3(-arrW, 0f, -arrW);

            arrow.Extrude(skinList, arrow.Delauny2D(skinList), ExprListGC.machThick, false);
            arrow.transform.SetParent(transform, false);

        }

        // ACTION Functions;
        public IEnumerator SetBits(Trit trit1, Trit trit2, int passCD) {
            if (trit2.state == 1)
                StartCoroutine(Discharge(20));

            // animate;
            for (int ii = passCD; ii > 1; ii--) {
                trit2.transform.position = Vector3.Lerp(trit2.transform.position, trit1.transform.position, (float)(passCD - ii) / passCD);
                //  yield return new WaitForFixedUpdate();
                yield return null;
            }

            // on complete;
            if (trit2.state == 1) {
                if (trit1.state == 0) {
                    trit1.SetState(1, passCD);
                    trit1.SetData();
                }
                else if (trit1.state == 1)
                    carry.CarryBit(trit1); // carry;
            }
            trit2.gameObject.SetActive(false);

            //if(trit2.parent.tritArr.IndexOf(trit2) == trit2.parent.tritArr.Count - 1) {
            //    // last bit in anding process;
            //    if (trit2.parent.parentWay && trit2.parent.parentWay.parFunct) {
            //        trit2.parent.parentWay.parent.GetComponent<ExprListGC>().Return();
            //    }
            //}

        }

        // ANIMATION Functions;
        IEnumerator Discharge(int passCD) {
            ring1.rend.material.color = Settings.onColor;
            arrow.rend.material.color = Settings.onColor;

            for (int ii = passCD; ii > 0; ii++) {
                Discharger((float)(passCD - ii) / passCD);
                //   yield return new WaitForFixedUpdate();
                yield return null;
            }

            Discharger(1f);

        }

        void Discharger(float derp) {
            ring1.rend.material.color = Color.Lerp(ring1.rend.material.color, Settings.dimColor, derp);
            arrow.rend.material.color = Color.Lerp(arrow.rend.material.color, Settings.dimColor, derp);

        }
    }
}
