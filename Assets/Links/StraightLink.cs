using UnityEngine;

public class StraightLink : Link {

    protected override void Draw(Polygon on) {
        final = new Vector3[2] { Vector3.zero, transform.InverseTransformPoint(To.transform.position) };
        if (detached)
            final = new Vector3[2] { transform.InverseTransformPoint(From.transform.position), transform.InverseTransformPoint(To.transform.position) };

        on.transform.localPosition = Vector3.Lerp(final[0], final[1], .5f);
        on.transform.localScale = new Vector3(LW * .5f, LW * .5f, Vector3.Distance(final[0], final[1]));
        on.transform.LookAt(To.transform);
    }

    public override float GetLength() {
        return Vector3.Distance(From.transform.position, To.transform.position);
    }
}

