using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;


public class StraightLink : Link {
    protected override void Draw(Polygon on) {
        //List<Vector3> final = new List<Vector3>();
        final.Clear();

        final.Add(From.transform.position);
        final.Add(To.transform.position);

        on.DrawLine(on.ListToArray(final), LW, false);
    }

    public override float GetLength()
    {
        return Vector3.Distance(From.transform.position, To.transform.position);
    }
}

