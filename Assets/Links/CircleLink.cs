using System;
using UnityEngine;


public class CircleLink : Link {
    public GameObject center;

    protected override void Draw(Polygon on) {
        final = ThreePtCurve(Vector3.zero, transform.InverseTransformPoint(To.transform.position), transform.InverseTransformPoint(center.transform.position));

        on.DrawLine(final, LW, false);
    }

    public override float GetLength() {
        Vector3 startV = From.transform.position;
        Vector3 endV = To.transform.position;
        Vector3 centV = center.transform.position;

        float d1 = Vector3.Distance(startV, centV);
        float d2 = Vector3.Distance(endV, centV);
        float d3 = Vector3.Distance(startV, endV);
        float rad = Mathf.Max(d1, d2);

        if (d1 < d2) {
            Vector3 temp = startV;
            startV = endV;
            
            endV = Lerp(centV, temp, rad/d1);
        }


        float A = Mathf.Acos(1f - (d3 * d3) / (2f * rad * rad));
        float C = Mathf.PI * rad * 2f;
        return (C * A) / (2f * Mathf.PI);
    }
       
    Vector3[] ThreePtCurve(Vector3 start, Vector3 end, Vector3 center) {
        int numCurv = Convert.ToInt32(GetLength() / 5f);
        if (numCurv <= 1) 
            numCurv = 2;        

        Vector3[] curve = new Vector3[numCurv];
        float d1 = Vector3.Distance(start, center);
        float d2 = Vector3.Distance(end, center);
        float rad = Mathf.Max(d1, d2);

        float endAlpha = Mathf.Asin((end.x - center.x) / rad);
        float alpha = Mathf.Asin((start.x - center.x) / rad);

        float inc = (endAlpha - alpha) / (float)numCurv;
        if (d1 >= d2) {
            alpha += inc;
        }
        Vector3 pt;
        for (int ii = 0; ii < numCurv; ii++) {
            if (center.z > 0) {
                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z - rad * Mathf.Cos(alpha));
            }
            else {
                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z + rad * Mathf.Cos(alpha));
            }
            alpha += inc;
            curve[ii] = pt;
        }

        return curve;
    }

    Vector3 Lerp(Vector3 A, Vector3 B, float t) {
        return A + (B - A) * t;
    }

}

