using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;


public class CircleLink : Link
{
    public Vector3 center;

    protected override void Draw(Polygon on)
    {
        final.Clear();
        int numCurv = System.Convert.ToInt32(Vector3.Distance(From.transform.position, To.transform.position) / 5f);

        Vector3[] tpc = ThreePtCurve(From.transform.position, To.transform.position, center, numCurv);
        final.InsertRange(0, tpc);
        
        on.DrawLine(on.ListToArray(final), LW, false);
    }

    Vector3[] ThreePtCurve(Vector3 start, Vector3 end, Vector3 center, int numCurv)
    {

        Vector3[] curve = new Vector3[numCurv];
        float d1 = Vector3.Distance(start, center);
        float d2 = Vector3.Distance(end, center);
        float rad = Mathf.Max(d1, d2);

        float endAlpha = Mathf.Asin((end.x - center.x) / rad);
        float alpha = Mathf.Asin((start.x - center.x) / rad);

        float inc = (endAlpha - alpha) / (float)numCurv;
        if (d1 >= d2)
        {
            alpha += inc;
        }
        Vector3 pt;
        for (int ii = 0; ii < numCurv; ii++)
        {
            if (center.z > 0)
            {
                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z - rad * Mathf.Cos(alpha));
            }
            else
            {
                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z + rad * Mathf.Cos(alpha));
            }
            alpha += inc;
            curve[ii] = pt;
        }

        return curve;
    }
}

