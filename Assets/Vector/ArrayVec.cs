using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* ARRAY is a vector of DataVec or ArrayVec or both;
*/

public class ArrayVec : Vector {

    // Persistent Vars;
    public List<Vector> elements = new List<Vector>();

    // Calibration Vars;
    float expD = 6f * Settings.globalScale;
    float spacing = 5f * Settings.globalScale;

    // INIT Functions;
    void Awake() {
        //labelText = Items.NewText("", false, 20, TextAnchor.MiddleLeft, true);
        //labelText.transform.parent.parent = transform;
        //labelText.gameObject.SetActive(false);
    }

    // ACTION Functions;
    public void AddData(int val, Waypoint toWP) {
        DataVec newDat = Items.NewData(new GameObject(), val);
        elements.Add(newDat);
    }

    public void Delete(int index) {
        Destroy(elements[index].gameObject);
        Destroy(inputWPs[index].gameObject);
        elements.Remove(elements[index]);
        inputWPs.Remove(inputWPs[index]);
    }

    public Vector Remove(int index) {
        elements[index].transform.parent = GameObject.FindGameObjectWithTag("MAIN").transform;
        Destroy(inputWPs[index].gameObject);
        Vector ret = elements[index];
        elements.Remove(ret);
        inputWPs.Remove(inputWPs[index]);
        return ret;
    }

    public ArrayVec Splice(int first, int length) {
        ArrayVec ret = Items.NewArray(length);
        for (int index = 0; index < length; ++index) {
            elements[index + first].transform.parent = GameObject.FindGameObjectWithTag("MAIN").transform;
            Destroy(inputWPs[index + first].gameObject);
            Vector r = elements[index + first];
            elements.Remove(ret);
            inputWPs.Remove(inputWPs[index + first]);
            ret.elements.Add(r);
        }
        return ret;
    }

    public override void Show(bool passShow) {
        base.Show(passShow);
        foreach (Vector elem in elements)
            elem.Show(passShow);
    }

    public override Vector Clone() {
        return (Vector)this;
    }

    public override IOFunct GetIOFunct() {
        if (ioFunct)
            return ioFunct;  // if IO funct has been set -> return;

        if (!returnTo)
            return null;
        else {
            ioFunct = returnTo.GetIOFunct();
            return ioFunct;
        }
    }

    public void AddInps(int length) {
        for (int ii = 0; ii < length; ii++)
            AddWaypoint(Items.NewWaypoint(true, "I", false), new Vector3(spacing * (-(float)length * .5f + ii + .5f * Settings.globalScale), 0f, 0f), "I");
    }

    void SpaceInps() {

    }

    // ANIMATION Functions;
    protected override IEnumerator Expand(int passCD) {
        for (int ii = passCD; ii >= 0; ii--) {
            int count = 0;
            foreach (Waypoint wp in inputWPs) {
                wp.transform.localPosition = Vector3.Lerp(wp.transform.localPosition, new Vector3(inputWPs.IndexOf(wp) * expD - inputWPs.Count * .5f * expD + expD * .5f, 0f, 0f), (passCD - ii) / passCD);
                count++;
            }
            if (parentWay) {
                // spread handles of parent WP;
                parentWay.Spread(inputWPs[0].transform.position, inputWPs[inputWPs.Count - 1].transform.position);
            }
            // yield return new WaitForFixedUpdate();
            yield return null;
        }
    }

    protected override IEnumerator Collapse(int passCD) {
        for (int ii = passCD; ii > 1; ii--) {
            foreach (Waypoint wp in inputWPs)
                wp.transform.localPosition = Vector3.Lerp(wp.transform.localPosition, Vector3.zero, (passCD - ii) / passCD);
            // yield return new WaitForFixedUpdate();
            yield return null;
        }
    }

    public override void GetBoundingBox() {
        // get bounding box of function AFTER all sub GOs have been initialized;
        boundingBox = Items.NewBoundingBox();
        boundingBox.transform.position = transform.position;
        float width = Vector3.Distance(inputWPs[inputWPs.Count - 1].transform.position, inputWPs[0].transform.position);
        boundingBox.transform.localScale = new Vector3(width, 1f, 5f);
        boundingBox.transform.parent = transform;
        boundingBox.transform.localRotation = Quaternion.Euler(Vector3.zero);
    }

}
