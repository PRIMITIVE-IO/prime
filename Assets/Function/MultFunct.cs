using UnityEngine;
using System.Collections;

public class MultFunct : Function {

    Polygon mult;
    Ring ring;

    // Multiplying Vars;    
    DataCont data1;
    DataCont data2;
    Trit checkTrit;
    int checkLevel;

    float sep = 10f;

    // INIT Functions;
    void Awake() {
        Waypoint retWay = Items.NewWaypoint(true, "U");
        AddWaypoint(retWay, Vector3.zero, "I"); // point for return Var;
        returnWP = retWay;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, -Settings.varD1), "I"); // point for adding Var;
    }

    public override void DrawBase() {
        // skeleton vars;
        float varD1 = Settings.varD1;
        float functW = varD1 / 3f;
        float y1 = -functW / Mathf.Sqrt(3f);
        float x1 = functW;
        float y2 = -varD1;

        // draw back and outline <=);
        Polygon outline = Items.NewPoly();

        float prct = .5f;
        int side = (int)(36 * prct);

        Vector3[] skinList = new Vector3[5 + side];
        skinList[0] = Vector3.zero;
        skinList[1] = new Vector3(-x1, 0f, y1);
        skinList[2] = new Vector3(-x1, 0f, y2);

        for (int ii = side - 1; ii >= 0; ii--) {
            skinList[3 + side - 1 - ii] = outline.VectArc(x1, ii * 360f / side, prct, prct * .5f * 360f + 360f / side * .5f * .5f, 0f, y2);
        }

        skinList[3 + side] = new Vector3(x1, 0f, y2);
        skinList[4 + side] = new Vector3(x1, 0f, y1);

        // draw outline;
        if (baseF) {
            outline.DrawLine(skinList, LW, true);
        }
        else {
            outline.DrawTube(skinList, LW * .5f, true);
        }
        outline.transform.parent = transform;
        outlineModels.Add(outline.rend);

        // draw back;
        Polygon flatBase = Items.NewPoly();
        flatBase.Draw3DPoly(skinList, flatBase.Delauny2D(skinList));
        backModels.Add(flatBase.rend);
        flatBase.transform.parent = transform;
        flatBase.transform.localScale = new Vector3((varD1 - LW) / varD1, 0f, .9792f);
        flatBase.transform.Translate(Vector3.back * LW * .5f);
    }

    public override void DrawMachinery() {
        mult = Items.NewPoly();
        mult.DrawCirc(1f, 1f);
        mult.transform.parent = transform;
        mult.transform.localPosition = new Vector3(0f, 0f, -Settings.varD1 * .5f);
        OpList.Add(mult.rend);

        ring = Items.NewRing();
        ring.transform.parent = transform;
        ring.transform.localPosition = new Vector3(0f, 0f, -Settings.varD1);
        machineModels.Add(ring.rend);
        ring.transform.Translate(Vector3.up * .5f);

        base.DrawMachinery();
    }

    // Action Functions;
    public override void Solve() {
        // start checking var 2;
        data1 = (DataCont)varList[0];
        data2 = (DataCont)varList[1];

        OpList[0].material.color = outlineColorList[2];
        ring.dat = data2;

        checkLevel = 0;
        checkTrit = data2.tritArr[checkLevel];

        Checker(System.Convert.ToInt32((float)(Settings.countDown) * .5f));
    }

    // Animation Functions;
    void Checker(int passCD) {
        if (checkLevel == data2.tritArr.Count - 1) {
            // last bit in Checking process -> V2 is base 2 -> merge;
            StartCoroutine(Merge(Settings.countDown));
            return;
        }

        //CHECK;
        if (ring.Check(checkTrit) == 1) {
            // SPLIT Mult function into the sum of two Mult functions;
            // creat 1 Add and 1 Mult function and make links;
            Vector3 homePos = localHomePos;
            AddFunct newAdd = (AddFunct)Items.NewFunct("ADD", false);
            newAdd.AttachTo(returnTo, returnToWP);
            Link newLink = Items.NewLink(baseF);
            newLink.LinkAB(newAdd, newAdd.returnWP, returnTo, returnToWP);
            newLink.StartCoroutine(newLink.UpdateLink());
            newAdd.returnLink = newLink;

            AttachTo(newAdd, newAdd.inputWPs[0]);
            if (!returnLink) {
                returnLink = Items.NewLink(baseF);
            }
            returnLink.LinkAB(this, returnWP, returnTo, returnToWP);
            returnLink.StartCoroutine(returnLink.UpdateLink());
            localHomePos = new Vector3(0f, sep, 0f);

            MultFunct newMult = (MultFunct)Items.NewFunct("MULT", false);
            newMult.AttachTo(newAdd, newAdd.inputWPs[1]);
            newMult.transform.position = transform.position;
            Link newLink2 = Items.NewLink(false);
            newLink2.LinkAB(newMult, newMult.returnWP, newMult.returnTo, newMult.returnToWP);
            newLink2.StartCoroutine(newLink2.UpdateLink());
            newMult.returnLink = newLink2;

            newAdd.localHomePos = homePos;
            newAdd.transform.localPosition = localHomePos;

            // clone v1 and put in new Mult; split v2 and put in new Mult;            
            DataCont cloneV1 = Items.NewData(System.Convert.ToInt32(data1.labelText.Text));
            newMult.inputWPs[0].ReceiveData(cloneV1, 0);
            //cloneV1.Toggle(true, 0);

            int splitVal = 1;
            for (int ii = 0; ii < checkLevel; ii++) {
                splitVal *= 2;
            }

            DataCont split2 = Items.NewData(splitVal);
            newMult.inputWPs[1].ReceiveData(split2, 0);
            //split2.Toggle(true, 0);

            StartCoroutine(checkTrit.Set(0, 0));
            checkTrit.SetData();
            data2.UpdateLabel();

            StartCoroutine(Spread(Settings.countDown, newMult));
        }
        
        // raise level of Ring;
        StartCoroutine(Rise(passCD));
    }

    IEnumerator Spread(int passCD, MultFunct newMult) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            transform.localPosition = Vector3.Lerp(transform.localPosition, new Vector3(0f, sep, 0f), (float)(passCD - ii) / passCD);
            newMult.transform.localPosition = Vector3.Lerp(newMult.transform.localPosition, new Vector3(0f, sep, -Settings.varD1 * 1.7f), (float)(passCD - ii) / passCD);

            yield return new WaitForFixedUpdate();
        }

        // On complete -> merge newMult;
        newMult.checkTrit = newMult.data2.tritArr[newMult.data2.tritArr.Count - 1];
        newMult.Merge(Settings.countDown);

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

        for (int ii = data2.tritArr.Count - 1; ii >= 0; ii--) {
            data1.tritArr.Insert(0, data2.tritArr[ii]);
            data2.tritArr[ii].transform.parent = data1.transform;
            data2.tritArr[ii].parent = data1;
            data1.dataArr.Insert(0, 0);
        }
        data2.tritArr.Clear();
        data2.dataArr.Clear();
        data1.UpdateLabel();
        data2.AutoDestroy();

        Return();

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
