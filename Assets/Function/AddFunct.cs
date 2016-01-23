using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AddFunct : Function {

    // Persistent Objects;
    GameObject adder;
    public Set set;
    public Carry carry;

    // Adding Vars;    
    DataVec data1;
    DataVec data2;
    Trit adderTrit1;
    Trit adderTrit2;
    int adderLevel;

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
        adder = DrawAdder(Settings.varD1);
        adder.transform.localPosition = Vector3.zero;
        adder.transform.Translate(Vector3.up * .5f * Settings.globalScale);
        machineModels.Add(set.ring1.rend);
        machineModels.Add(set.arrow.rend);
        base.DrawMachinery();
    }

    GameObject DrawAdder(float varD1) {
        GameObject newAdder = new GameObject();
        newAdder.name = "Adder";

        // draw plus sign;
        float plusR = 2.5f * Settings.globalScale;
        float sLW = .6f * Settings.globalScale;
        float outerA = Mathf.Atan(.5f * LW / plusR);

        // draw +;
        Vector3[] skinList = new Vector3[3 * 4];
        int[] indList = new int[4 * 6 + 6];
        int[] insList;
        float alph1;
        float alph2;
        float alph3;
        for (int ii = 0; ii < 4; ii++) {
            alph1 = ii * Mathf.PI * 2f / 4f - outerA;
            alph2 = ii * Mathf.PI * 2f / 4f + outerA;
            alph3 = ii * Mathf.PI * 2f / 4f + Mathf.PI / 4f;
            skinList[ii * 3] = new Vector3(plusR * Mathf.Sin(alph1), 0f, plusR * Mathf.Cos(alph1));
            skinList[ii * 3 + 1] = new Vector3(plusR * Mathf.Sin(alph2), 0f, plusR * Mathf.Cos(alph2));
            skinList[ii * 3 + 2] = new Vector3(sLW * Mathf.Sin(alph3), 0f, sLW * Mathf.Cos(alph3));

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

        Polygon plus = Items.NewPoly(false);
        plus.Draw3DPoly(skinList, indList);
        plus.transform.parent = newAdder.transform;
        plus.transform.Translate(Vector3.back * varD1 * .5f);
        plus.transform.Translate(Vector3.up * .5f * Settings.globalScale);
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

        newAdder.transform.parent = graphicalGO.transform;
        return newAdder;
    }

    // ACTION Functions;
    public override IEnumerator GraphicalSolve(params int[] values) {

        if (Settings.ExplodeTrits) {
            OpList[0].material.color = outlineColorList[2];
            set.data2 = data2;

            adderLevel = 0;
            adderTrit1 = data1.tritArr[adderLevel];
            adderTrit2 = data2.tritArr[adderLevel];

            Adder(System.Convert.ToInt16((float)(Settings.countDown) * .5f));
        }


        //yield return new WaitForSeconds(1);

        yield return StartCoroutine(SetState(2, Settings.realCountDown));
        //yield return StartCoroutine(SetState())
    }

    public override IEnumerator GraphicalReturn(params int[] values) {

        if (Settings.ExplodeTrits) {
            AddSemanticController filth = GetComponent<AddSemanticController>();
            data1 = Items.NewData(new GameObject(), filth.a1);
            data2 = Items.NewData(new GameObject(), filth.a2);


            OpList[0].material.color = outlineColorList[2];
            set.data2 = data2;

            adderLevel = 0;
            adderTrit1 = data1.tritArr[adderLevel];
            adderTrit2 = data2.tritArr[adderLevel];
        }

        //Adder(System.Convert.ToInt16((float)(Settings.countDown) * .5f));
        yield return StartCoroutine(SetState(1, Settings.realCountDown));
        //yield return null;
    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }

    void MathlessAdder() {

    }

    void Adder(int passCD) {
        //SET;
        if (!set.isActiveAndEnabled)
            return;
        set.StartCoroutine(set.SetBits(adderTrit1, adderTrit2, passCD));
        adderLevel++;

        if (adderLevel == data2.tritArr.Count)
            return; // last bit in anding process;

        if (adderLevel == data1.tritArr.Count)
            data1.AddTrit(0); // add bit to top of Var1;


        if (data1.tritArr.Count > adderLevel && data2.tritArr.Count > adderLevel) {
            adderTrit1 = data1.tritArr[adderLevel];
            adderTrit2 = data2.tritArr[adderLevel];

            // raise level of ADDER;
            StartCoroutine(Rise(passCD));
        }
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

