using Items;
using UnityEngine;

namespace Links
{
    public class StraightLink : Link
    {
        protected override void Draw(Polygon on)
        {
            final = new Vector3[2]
            {
                transform.InverseTransformPoint(From.transform.position),
                transform.InverseTransformPoint(To.transform.position)
            };

            final[0] = new Vector3(final[0].x, final[0].y + Clones.IndexOf(on) * stackD, final[0].z);
            final[1] = new Vector3(final[1].x, final[1].y + Clones.IndexOf(on) * stackD, final[1].z);

            on.transform.localPosition = Vector3.Lerp(final[0], final[1], .5f);
            on.transform.localScale = new Vector3(LW * .5f, LW * .5f, Vector3.Distance(final[0], final[1]));
            on.transform.LookAt(transform.TransformPoint(final[1]));
        }

        public override float GetLength()
        {
            return Vector3.Distance(From.transform.position, To.transform.position);
        }
    }
}