using UnityEngine;

namespace Items
{
    public class BoundingBox : MonoBehaviour
    {
        public BoxCollider boxCol;

        public float diagonal;
        public float longLeg;
        public float shortLeg;
        public bool wide;

        public void SetSize(Vector3 center, Vector3 size)
        {
            transform.position = center;
            boxCol.size = size;
            SetLegs();
        }

        void SetLegs()
        {
            Vector3 box = boxCol.size;
            Vector3 tSize = new(box.x * transform.localScale.x * .5f, box.y * transform.localScale.y * .5f,
                box.z * transform.localScale.z * .5f);
            float shortest = Mathf.Min(tSize.x, tSize.y, tSize.z);

            longLeg = Mathf.Max(tSize.x, tSize.y, tSize.z);
            shortLeg = tSize.x + tSize.y + tSize.z - longLeg - shortest;

            diagonal = Mathf.Sqrt(longLeg * longLeg + shortLeg * shortLeg);

            if (tSize.x > tSize.z)
                wide = true;
        }

        public bool CornerInside(BoundingBox passBox)
        {
            if (Quaternion.Angle(transform.rotation, passBox.transform.rotation) < 5f)
            {
                // boxes are close enough in rotation to check closest edges;
                float leg1 = wide ? longLeg : shortLeg;
                float leg2 = wide ? passBox.longLeg : passBox.shortLeg;

                if (Vector3.Distance(transform.position, passBox.transform.position) - leg1 - leg2 < 0f)
                    return true;

                return false;
            }

            // generate un-rotated corner;
            Vector3 corner1 = new(transform.position.x - longLeg, 0f, transform.position.z - shortLeg);
            Vector3 corner2 = new(transform.position.x - longLeg, 0f, transform.position.z + shortLeg);
            if (!wide)
            {
                corner1 = new Vector3(transform.position.x - shortLeg, 0f, transform.position.z - longLeg);
                corner2 = new Vector3(transform.position.x - shortLeg, 0f, transform.position.z + longLeg);
            }

            // generate rotated corners;
            Vector3[] fourPts = new Vector3[4];
            fourPts[0] = RotatePoint(transform.position, transform.eulerAngles.y * 180f / Mathf.PI, corner1);
            fourPts[1] = RotatePoint(transform.position, transform.eulerAngles.y * 180f / Mathf.PI, corner2);
            fourPts[2] = RotatePoint(transform.position, transform.eulerAngles.y * 180f / Mathf.PI + Mathf.PI, corner1);
            fourPts[3] = RotatePoint(transform.position, transform.eulerAngles.y * 180f / Mathf.PI + Mathf.PI, corner2);

            // determine closest corner to passBox;
            float closestD = Mathf.Min(Vector3.Distance(passBox.transform.position, fourPts[0]),
                Vector3.Distance(passBox.transform.position, fourPts[1]),
                Vector3.Distance(passBox.transform.position, fourPts[2]),
                Vector3.Distance(passBox.transform.position, fourPts[3]));

            // normalize closest corner to passBox local space;
            Vector3 transfPt = Vector3.zero;
            if (Vector3.Distance(passBox.transform.position, fourPts[0]) <= closestD)
                transfPt = passBox.transform.InverseTransformPoint(fourPts[0]);
            else if (Vector3.Distance(passBox.transform.position, fourPts[1]) <= closestD)
                transfPt = passBox.transform.InverseTransformPoint(fourPts[1]);
            else if (Vector3.Distance(passBox.transform.position, fourPts[2]) <= closestD)
                transfPt = passBox.transform.InverseTransformPoint(fourPts[2]);
            else if (Vector3.Distance(passBox.transform.position, fourPts[3]) <= closestD)
                transfPt = passBox.transform.InverseTransformPoint(fourPts[3]);

            if (passBox.wide)
            {
                if (transfPt.x < passBox.longLeg && transfPt.x > -passBox.longLeg && transfPt.z < passBox.shortLeg &&
                    transfPt.z > -passBox.shortLeg)
                    return true; // closest corner is inside passBox;
            }
            else
            {
                if (transfPt.x < passBox.shortLeg && transfPt.x > -passBox.shortLeg && transfPt.z < passBox.longLeg &&
                    transfPt.z > -passBox.longLeg)
                    return true; // closest corner is inside passBox;
            }

            return false;
        }

        Vector3 RotatePoint(Vector3 center, float angle, Vector3 p)
        {
            float s = Mathf.Sin(angle);
            float c = Mathf.Cos(angle);

            // translate point back to origin:
            p.x -= center.x;
            p.z -= center.z;

            // rotate point
            float xnew = p.x * c - p.z * s;
            float znew = p.x * s + p.z * c;

            // translate point back:
            p.x = xnew + center.x;
            p.z = znew + center.z;
            return p;
        }

        public bool Collides(BoundingBox passBox)
        {
            if (Vector3.Distance(transform.position, passBox.transform.position) - diagonal - passBox.diagonal > 0f)
                return false; // boxes are too far away for even extreme corners to intersect;
            if (Vector3.Distance(transform.position, passBox.transform.position) - shortLeg - passBox.shortLeg <= 0f)
                return true; // boxes are close enough to always overlap;

            /*
         * Performance of these algorithms are too low
        if (passBox.boxCol.bounds.Contains(boxCol.ClosestPointOnBounds(passBox.transform.position)))
            return true;
        if (boxCol.bounds.Contains(passBox.boxCol.ClosestPointOnBounds(transform.position)))
            return true;
            */

            if (CornerInside(passBox) || passBox.CornerInside(this))
                return true; // the closest corner of one box is inside of the other box;

            return false;
        }
    }
}