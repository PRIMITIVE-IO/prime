using UnityEngine;
using System.Collections;

public class MultFunct : Function {

    Polygon mult;
    Ring ring;

    // Multiplying Vars;    
    DataVec data1;
    DataVec data2;
    Trit checkTrit;
    int checkLevel;

    float sep = 3f * Settings.globalScale;

    // INIT Functions;
    protected new void Awake() {
        backType = 2;
        Waypoint retWay = Items.NewWaypoint(true, "U");
        AddWaypoint(retWay, Vector3.zero, "I"); // point for return Var;
        returnWP = retWay;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, -Settings.varD1), "I"); // point for adding Var;

        StraightLink sL = Items.NewStraightLink(returnWP, inputWPs[1], transform);
        internalLinks.Add(sL);
        sL.Show(false);
        inputWPs[1].myReceiveLink = sL;

        sL = Items.NewStraightLink(returnWP, inputWPs[1], transform);
        shiftLinks.Add(sL);
        sL.Show(false);
    }

    public override void DrawMachinery() {
        mult = Items.NewPoly(false);
        mult.DrawCirc(1f * Settings.globalScale, 1f);
        mult.transform.parent = graphicalGO.transform;
        mult.transform.localPosition = new Vector3(0f, .5f * Settings.globalScale, -Settings.varD1 * .5f);
        OpList.Add(mult.rend);

        ring = Items.NewRing();
        ring.transform.parent = graphicalGO.transform;
        ring.transform.localPosition = new Vector3(0f, 0f, -Settings.varD1);
        machineModels.Add(ring.rend);
        ring.transform.Translate(Vector3.up * .5f * Settings.globalScale);

        base.DrawMachinery();
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        StartCoroutine(SetState(2, Settings.realCountDown));
        yield return null;

    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        if (Settings.ExplodeSolve) {
            data1 = (DataVec)varList[0];
            data2 = (DataVec)varList[1];

            OpList[0].material.color = outlineColorList[2];
            ring.dat = data2;

            checkLevel = 0;
            checkTrit = data2.tritArr[checkLevel];

            Checker(System.Convert.ToInt16((float)(Settings.countDown) * .5f));
            //yield return new WaitForSeconds(1);
        }
        StartCoroutine(SetState(1, Settings.realCountDown));
        yield return null;
    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }
      
    // Animation Functions;
    void Checker(int passCD) {
        if (checkLevel == data2.tritArr.Count - 1) {
            // last bit in Checking process -> V2 is base 2 -> merge;
            StartCoroutine(Merge(Settings.realCountDown));
            return;
        }

        //CHECK;
        if (ring.Check(checkTrit) == 1) {
            // SPLIT Mult function into the sum of two Mult functions;
            multStack = true;

            // creat Add and also attach to returnToWP;
            AddFunct newAdd = (AddFunct)Items.NewFunct(new GameObject(), "ADD", false, 0);
            newAdd.Hold = false;
            newAdd.multStack = true;
            newAdd.AttachTo(returnToWP);

            if (checkLevel > 0) {
                // if not base add-> move up and link back down; 
                newAdd.transform.Translate(Vector3.up * sep);

            }

            // re-attach this mult to newAdd;
            AttachTo(newAdd.inputWPs[0]);
            localHomePos = new Vector3(0f, sep, 0f);

            // create second Mult;
            MultFunct newMult = (MultFunct)Items.NewFunct(new GameObject(), "MULT", false, 0);
            newMult.Hold = false;
            newMult.multStack = true;
            newMult.AttachTo(newAdd.inputWPs[1]);
            newMult.transform.position = transform.position;
            newMult.localHomePos = new Vector3(0f, sep, -Settings.varD1 * 1.7f);

            // clone v1 and put in new Mult;         
            DataVec cloneV1 = (DataVec)data1.Clone();
            cloneV1.Toggle(true, 0);

            // split v2 and put in new Mult;
            int splitVal = 1;
            for (int ii = 0; ii < checkLevel; ii++) {
                splitVal *= 2;
            }

            DataVec split2 = Items.NewData(new GameObject(), splitVal);
            split2.Toggle(true, 0);

            checkTrit.StartCoroutine(checkTrit.SetState(0, 0));
            checkTrit.SetData();
            data2.UpdateLabel();

            StartCoroutine(Spread(Settings.realCountDown, newMult));
        }

        // raise level of Ring;
        StartCoroutine(Rise(passCD));
    }

    IEnumerator Spread(int passCD, MultFunct newMult) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            transform.localPosition = Vector3.Lerp(transform.localPosition, localHomePos, (float)(passCD - ii) / passCD);
            newMult.transform.localPosition = Vector3.Lerp(newMult.transform.localPosition, newMult.localHomePos, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // On complete -> merge newMult;
        if (newMult.data2.tritArr.Count > 0)
            newMult.checkTrit = newMult.data2.tritArr[newMult.data2.tritArr.Count - 1];

        newMult.Merge(Settings.realCountDown);

    }

    IEnumerator Merge(int passCD) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            data1.transform.localPosition = Vector3.Lerp(data1.transform.localPosition, new Vector3(data1.transform.localPosition.x, checkTrit.transform.localPosition.y, data1.transform.localPosition.z), (float)(passCD - ii) / passCD);
            data2.transform.position = Vector3.Lerp(data2.transform.position, new Vector3(data1.transform.position.x, data2.transform.position.y, data1.transform.position.z), (float)(passCD - ii) / passCD);
            ring.transform.position = checkTrit.transform.position;
            yield return new WaitForFixedUpdate();
        }

        // On complete -> merge;
        data1.transform.localPosition = new Vector3(data1.transform.localPosition.x, checkTrit.transform.localPosition.y, data1.transform.localPosition.z);
        data2.transform.position = new Vector3(data1.transform.position.x, data2.transform.position.y, data1.transform.position.z);
        ring.transform.position = checkTrit.transform.position;

        data2.RemoveTritAt(data2.tritArr.Count - 1);
        Destroy(ring.gameObject);

        for (int ii = 0; ii < data2.tritArr.Count; ii++) {
            data1.tritArr.Insert(0, data2.tritArr[ii]);
            data2.tritArr[ii].transform.parent = data1.transform;
            data2.tritArr[ii].parent = data1;
            data1.dataArr.Insert(0, 0);
        }
        data2.tritArr.Clear();
        data2.dataArr.Clear();
        data1.UpdateLabel();
        data2.AutoDestroy();

        data1.transform.localPosition = Vector3.zero;
        data1.tritArr[0].transform.localPosition = Vector3.zero;
        for (int jj = 1; jj < data1.tritArr.Count; jj++) {
            data1.tritArr[jj].transform.localPosition = new Vector3(0f, data1.tritArr[jj - 1].transform.localPosition.y + data1.exD, 0f);
        }

        data1.Toggle(false, Settings.realCountDown);

    }

    IEnumerator Rise(int passCD) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            ring.transform.position = Vector3.Lerp(ring.transform.position, checkTrit.transform.position, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete: check next level;
        checkLevel++;
        checkTrit = data2.tritArr[checkLevel];

        ring.transform.position = checkTrit.transform.position;
        Checker(passCD);
    }


}