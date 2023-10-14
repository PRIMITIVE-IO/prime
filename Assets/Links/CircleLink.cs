using System;
using System.Collections;
using Function;
using Items;
using Object;
using UnityEngine;

namespace Links
{
    public class CircleLink : Link
    {
        public ObjectGC center;
        public IOGC placeHolder;
        public bool tailOut = true;

        protected override void Draw(Polygon on)
        {
            final = ThreePtCurve(transform.InverseTransformPoint(From.transform.position),
                transform.InverseTransformPoint(To.transform.position),
                transform.InverseTransformPoint(center.transform.position));
            on.GetComponent<Polygon>().DrawLine(final, LW, false, 2);
        }

        public override float GetLength()
        {
            Vector3 startV = From.transform.position;
            Vector3 endV = To.transform.position;
            Vector3 centV = center.transform.position;

            float d1 = Vector3.Distance(startV, centV);
            float d2 = Vector3.Distance(endV, centV);
            float d3 = Vector3.Distance(startV, endV);
            float rad = Mathf.Max(d1, d2);

            if (d1 < d2)
            {
                Vector3 temp = startV;
                startV = endV;
                endV = Lerp(centV, temp, rad / d1);
            }

            float A = Mathf.Acos(1f - (d3 * d3) / (2f * rad * rad));
            float C = Mathf.PI * rad * 2f;
            return (C * A) / (2f * Mathf.PI);
        }

        Vector3[] ThreePtCurve(Vector3 start, Vector3 end, Vector3 passCenter)
        {
            int numCurv = Convert.ToInt16(GetLength() / Settings.globalScale);
            if (numCurv <= 1)
                numCurv = 2;

            Vector3[] curve = new Vector3[numCurv + 1];
            float d1 = Vector3.Distance(start, passCenter);
            float d2 = Vector3.Distance(end, passCenter);
            float rad = Mathf.Max(d1, d2);
            if (!tailOut)
                rad = Mathf.Min(d1, d2);

            float endAlpha = Mathf.Atan2((end.x - passCenter.x), (end.z - passCenter.z));
            float alpha = Mathf.Atan2((start.x - passCenter.x), (start.z - passCenter.z));

            float inc = (endAlpha - alpha) / (numCurv - 1);

            curve[0] = start;
            if (d1 >= d2)
                alpha += inc;

            Vector3 pt;
            for (int ii = 1; ii < numCurv; ii++)
            {
                pt = new Vector3(passCenter.x + rad * Mathf.Sin(alpha), start.y, passCenter.z + rad * Mathf.Cos(alpha));
                alpha += inc;
                curve[ii] = pt;
            }

            curve[curve.Length - 1] = end;
            return curve;
        }

        Vector3 Lerp(Vector3 A, Vector3 B, float t)
        {
            return A + (B - A) * t;
        }

        protected override IEnumerator UpdateDelay()
        {
            yield return null;

            if (center == null)
            {
                if (placeHolder == null)
                {
                    update = false;
                    yield break;
                }

                center = placeHolder.parentFDGC.parentObj;
            }

            foreach (Polygon clone in Clones)
                if (clone.gameObject.activeInHierarchy &&
                    (lastF != From.transform.position || lastT != To.transform.position))
                    PerformUpdateLink(clone);

            update = false;
        }

        public override void PerformUpdateLink(Polygon clone)
        {
            if (center == null)
            {
                if (placeHolder == null)
                    return;
                center = placeHolder.parentFDGC.parentObj;
            }

            transform.position = center.transform.position;
            transform.rotation = center.transform.rotation;

            Draw(clone);

            lastF = From.transform.position;
            lastT = To.transform.position;
        }
    }
}