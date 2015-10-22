using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AddFunct : Function {

    // Persistent Objects;
    GameObject adder;
    public Set set;
    public Carry carry;

    // Adding Vars;    
    DataCont data1;
    DataCont data2;
    Trit adderTrit1;
    Trit adderTrit2;
    int adderLevel;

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
        adder = DrawAdder(Settings.varD1);
        adder.transform.Translate(Vector3.up * .5f);
        machineModels.Add(set.ring1.rend);
        machineModels.Add(set.arrow.rend);
        base.DrawMachinery();
    }

    GameObject DrawAdder(float varD1) {
        GameObject newAdder = new GameObject();
        newAdder.name = "Adder";

        // draw plus sign;
        float plusR = 2.5f;
        float sLW = .5f;
        float outerChord = Mathf.Atan( LW / plusR);
        float innerChord = Mathf.Atan( LW / sLW);

        // draw +;
        Vector3[] skinList = new Vector3[3 * 4];
        int[] indList = new int[4 * 6 + 6];
        int[] insList;
        for (int ii = 0; ii < 4; ii++) {
            skinList[ii * 3] = new Vector3(plusR * Mathf.Sin(ii * Mathf.PI * 2f / 4f - outerChord), 0f, plusR * Mathf.Cos(ii * Mathf.PI * 2f / 4f - outerChord));
            skinList[ii * 3 + 1] = new Vector3(plusR * Mathf.Sin(ii * Mathf.PI * 2f / 4f + outerChord), 0f, plusR * Mathf.Cos(ii * Mathf.PI * 2f / 4f + outerChord));
            skinList[ii * 3 + 2] = new Vector3(sLW * Mathf.Sin(ii * Mathf.PI * 2f / 4f + innerChord), 0f, sLW * Mathf.Cos(ii * Mathf.PI * 2f / 4f + innerChord));

            if (ii < 3) {
                insList = new int[3] { ii * 3 + 0, ii * 3 + 1, ii * 3 + 2 };
                insList.CopyTo(indList, 6 * ii);

                insList = new int[] { ii * 3 + 2, ii * 3 + 3, ii * 3 + 5 };
                insList.CopyTo(indList, 6 * ii + 3);
            }
            else {
                insList = new int[3] { ii * 3 + 0, ii * 3 + 1, ii * 3 + 2 };
                insList.CopyTo(indList, 6 * ii);

                insList = new int[] { ii * 3 + 2, 0, 2 };
                insList.CopyTo(indList, 6 * ii + 3);
            }

        }

        // center box;
        insList = new int[3] { 2, 5, 8 };
        insList.CopyTo(indList, 24);

        insList = new int[3] { 8, 11, 2 };
        insList.CopyTo(indList, 27);

        Polygon plus = Items.NewPoly();
        plus.Draw3DPoly(skinList, indList);
        plus.transform.parent = newAdder.transform;
        plus.transform.Translate(Vector3.back * varD1 * .5f);
        OpList.Add(plus.rend);

        // draw SET <=();
        GameObject setGO = new GameObject();
        setGO.name = "Set";
        set = (Set)setGO.AddComponent<Set>();
        set.transform.parent = newAdder.transform;

        // draw CARRIER;
        GameObject carrierGO = new GameObject();
        carrierGO.name = "Carrier";
        carrierGO.transform.parent = newAdder.transform;
        carry = (Carry)carrierGO.AddComponent<Carry>();
        carry.transform.Translate(Vector3.forward * varD1 * .5f);
        set.carry = carry;
        set.parent = this;

        newAdder.transform.parent = transform;
        return newAdder;
    }

    // ACTION Functions;
    public override bool Solve() {
        if (!base.Solve()) {
            return false;
        }

        // start adding function -> AND and SET and CARRY;
        data1 = (DataCont)inputWPs[0].passenger;
        data2 = (DataCont)inputWPs[1].passenger;

        OpList[0].material.color = outlineColorList[2];
        set.data2 = data2;

        adderLevel = 0;
        adderTrit1 = data1.tritArr[adderLevel];
        adderTrit2 = data2.tritArr[adderLevel];

        Adder(System.Convert.ToInt32((float)(Settings.countDown) * .5f));
        return true;
    }

    void Adder(int passCD) {
        //SET;
        set.StartCoroutine(set.SetBits(adderTrit1, adderTrit2, passCD));
        adderLevel++;

        if (adderLevel == data2.tritArr.Count) {
            // last bit in anding process;
            return;
        }

        if (adderLevel == data1.tritArr.Count) {
            data1.AddTrit(0); // add bit to top of Var1;
        }
        adderTrit1 = data1.tritArr[adderLevel];
        adderTrit2 = data2.tritArr[adderLevel];

        // raise level of ADDER;
        StartCoroutine(Rise(passCD));
    }

    IEnumerator Rise(int passCD) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            adder.transform.position = Vector3.Lerp(adder.transform.position, adderTrit1.transform.position, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete: add next level;
        adder.transform.position = adderTrit1.transform.position;
        Adder(passCD);
    }

}

