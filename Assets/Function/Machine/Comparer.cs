using System.Collections;
using Items;
using UnityEngine;
using Vector;

namespace Function.Machine
{
    public class Comparer : MonoBehaviour {

        // Persistent Objs;
        public Socket ring1;
        public Socket ring2;
        public Polygon eqBack;
        public Polygon topEq;
        public Polygon botEq;

        Vector2[] eqAng = new Vector2[3] { new(0f, 0f), new(-30f, 30f), new(30f, -30f) };

        int answer;
        float LW = 1f * Settings.globalScale;

        public void DrawComparer(float x1, float x2, float h) {
            // <=>;
            Vector3[] skinL = new Vector3[6];
            float wid = 7f * Settings.globalScale;
            float hei = 4f * Settings.globalScale;
            skinL[0] = new Vector3(-x1, 0f, 0f);
            skinL[1] = new Vector3(wid, 0f, -hei);
            skinL[2] = new Vector3(-wid, 0f, -hei);
            skinL[3] = new Vector3(x1, 0f, 0f);
            skinL[4] = new Vector3(-wid, 0f, hei);
            skinL[5] = new Vector3(wid, 0f, hei);

            int[] indList = new int[12] { 0, 1, 5, 1, 2, 5, 3, 4, 2, 2, 4, 5 };

            eqBack = Items.Items.NewPoly(false);
            eqBack.Extrude(skinL, indList, h, false);
            eqBack.transform.SetParent(transform, false);
            eqBack.transform.Translate(Vector3.left * x2);

            // ()   ();
            ring1 = Items.Items.NewSocket();
            ring1.transform.SetParent(transform, false);
            ring1.transform.Translate(Vector3.left * x2 * 2f);

            ring2 = Items.Items.NewSocket();
            ring2.transform.SetParent(transform, false);

            // draw =;
            float equalR = 2.5f * Settings.globalScale;
            float equalS = 1f * Settings.globalScale;

            topEq = Items.Items.NewPoly(false);
            Vector3[] pts = new Vector3[2] { new(-equalR, 0f, equalS), new(equalR, 0f, equalS) };
            topEq.DrawLine(pts, LW, false, 2);
            topEq.colorList = new Color[5] { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };
            topEq.transform.SetParent(transform, false);
            topEq.transform.Translate(Vector3.left * x2);
            topEq.transform.Translate(Vector3.up * .5f * Settings.globalScale);

            botEq = Items.Items.NewPoly(false);
            pts = new Vector3[2] { new(-equalR, 0f, -equalS), new(equalR, 0f, -equalS) };
            botEq.DrawLine(pts, LW, false, 2);
            botEq.colorList = new Color[5] { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };
            botEq.transform.SetParent(transform, false);
            botEq.transform.Translate(Vector3.left * x2);
            botEq.transform.Translate(Vector3.up * .5f * Settings.globalScale);

        }

        public int Compare(Trit trit1, Trit trit2) {
            int ret = 0;
            if (trit1.state > trit2.state)
                ret = -1;
            else if (trit2.state > trit1.state)
                ret = 1;
            else if (trit1.state == 1 && trit2.state == 1)
                ret = 2;

            LightComp(ret);

            return ret;
        }

        void LightComp(int passState) {
            int disCD = 20;
            switch (passState) {
                case -1:
                    StartCoroutine(ring1.Discharge(ring1.rend, disCD));
                    break;
                case 1:
                    StartCoroutine(ring2.Discharge(ring2.rend, disCD));
                    break;
                case 2:
                    StartCoroutine(ring1.Discharge(ring1.rend, disCD));
                    StartCoroutine(ring2.Discharge(ring2.rend, disCD));
                    StartCoroutine(Discharge(eqBack.rend, disCD));
                    break;
            }
        }

        public void SetEq(int passState) {
            answer = passState;
            int angVect = answer;
            if (answer == -1)
                angVect = 2;
            topEq.transform.Rotate(Vector3.up, eqAng[angVect].x);
            botEq.transform.Rotate(Vector3.up, eqAng[angVect].y);
        }

        // ANIMATION Functions;
        IEnumerator Discharge(Renderer rend, int passCD) {
            rend.material.color = Settings.onColor;

            for (int ii = passCD; ii > 0; ii++) {
                Discharger(rend, (float)(passCD - ii) / passCD);
                yield return null;
            }

            Discharger(rend, 1f);

        }

        void Discharger(Renderer rend, float derp) {
            rend.material.color = Color.Lerp(rend.material.color, Settings.dimColor, derp);

        }

    }
}
