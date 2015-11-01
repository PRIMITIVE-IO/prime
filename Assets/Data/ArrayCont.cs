using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* ARRAYCONT is a vector of DataCont or ArrayCont or both;
*/

public class ArrayCont : Vector {

    // Persistent Vars;
    public List<Vector> elements = new List<Vector>();
    public List<Waypoint> mounts = new List<Waypoint>();
    
    // Calibration Vars;
    float expD = 6f;

    // INIT Functions;
    void Awake() {
        labelText = Items.NewText("", 1, 0, 20f, TTextAlignment.Left, false);
        labelText.transform.parent.parent = transform;
        labelText.gameObject.SetActive(false);
    }

    // ACTION Functions;
    public void AddElem(Vector passElem) {
       
    }

     public void AddData(int val, Waypoint toWP) {
        DataCont newDat = Items.NewData(val);
        toWP.ReceiveData(newDat, 0);
        elements.Add(newDat);
    }

    public void Delete(int index) {
        Destroy(elements[index].gameObject);
        Destroy(mounts[index].gameObject);
        elements.Remove(elements[index]);
        mounts.Remove(mounts[index]);
    }

    public Vector Remove(int index) {
        elements[index].transform.parent = GameObject.FindGameObjectWithTag("MAIN").transform;
        Destroy(mounts[index].gameObject);
        Vector ret = elements[index];
        elements.Remove(ret);
        mounts.Remove(mounts[index]);
        return ret;
    }

    public ArrayCont Splice(int first, int length) {
        ArrayCont ret = Items.NewArray();
        for (int index = 0; index < length; ++index) {
            elements[index + first].transform.parent = GameObject.FindGameObjectWithTag("MAIN").transform;
            Destroy(mounts[index + first].gameObject);
            Vector r = elements[index + first];
            elements.Remove(ret);
            mounts.Remove(mounts[index + first]);
            ret.AddElem(r);
        }
        return ret;
    }

    public override void Show(bool passShow) {
        base.Show(passShow);
        foreach (Vector elem in elements) {
            elem.Show(passShow);
        }
    }

    public override Vector Clone() {
        return (Vector) this;
    }

    // ANIMATION Functions;
    protected override IEnumerator Expand(int passCD) {
        for (int ii = passCD; ii >= 0; ii--) {
            int count = 0;
            foreach (Waypoint wp in mounts) {
                wp.transform.localPosition = Vector3.Lerp(wp.transform.localPosition, new Vector3(mounts.IndexOf(wp) * expD - mounts.Count * .5f * expD + expD * .5f, 0f, 0f), (passCD - ii) / passCD);
                count++;
            }
            if (parentWay) {
                // spread handles of parent WP;
                parentWay.Spread(mounts[0].transform.position, mounts[mounts.Count - 1].transform.position);
            }
            yield return new WaitForFixedUpdate();
        }
    }

    protected override IEnumerator Collapse(int passCD) {
        for (int ii = passCD; ii >= 0; ii--) {
            foreach (Waypoint wp in mounts) {
                wp.transform.localPosition = Vector3.Lerp(wp.transform.localPosition, Vector3.zero, (passCD - ii) / passCD);
            }
            yield return new WaitForFixedUpdate();
        }
    }
  
}
