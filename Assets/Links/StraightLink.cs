using UnityEngine;

public class StraightLink : Link {

    protected override void Draw(Polygon on) {
        final = new Vector3[2] { Vector3.zero, transform.InverseTransformPoint(To.transform.position) };

        on.DrawLine(final, LW, false);
    }

    public override float GetLength() {
        return Vector3.Distance(From.transform.position, To.transform.position);
    }
}

