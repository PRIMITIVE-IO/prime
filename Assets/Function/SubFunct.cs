using UnityEngine;
using System.Collections;
using System.Collections.Generic;

//
//  NOTE: SUBFUNCT IS CURRENTLY A CLONE OF ADDFUNCT.
//
//
//

public class SubFunct : Function {

    // Persistent Objects;
    GameObject adder;
    public Set set;
    public Carry carry;

    // Adding Vars;    
    //  DataVec data1;
    //  DataVec data2;
    //  Trit adderTrit1;
    //  Trit adderTrit2;
    //   int adderLevel;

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

        Polygon min = Items.NewPoly(false);
        min.DrawLine(new Vector3[2] { new Vector3(0f, 0f, -2.5f * Settings.globalScale), new Vector3(0f, 0f, 2.5f * Settings.globalScale) }, .6f * Settings.globalScale, false);
        min.transform.SetParent(newAdder.transform, false);
        min.transform.Translate(Vector3.back * varD1 * .5f);
        min.transform.Translate(Vector3.up * Settings.globalScale * .5f);
        OpList.Add(min.rend);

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

#warning set parent not set. this is temp
        //set.parent = this;

        newAdder.transform.parent = graphicalGO.transform;
        return newAdder;
    }

    // ACTION Functions;
    public override IEnumerator GraphicalSolve(params int[] values) {
        if (Settings.ExplodeTrits) {
            OpList[0].material.color = outlineColorList[2];
            //   set.data2 = data2;

            // adderLevel = 0;
            //adderTrit1 = data1.tritArr[adderLevel];
            // adderTrit2 = data2.tritArr[adderLevel];

            Adder(System.Convert.ToInt16((float)(Settings.countDown) * .5f));

        }

        StartCoroutine(SetState(2, Settings.realCountDown));
        yield return null;

    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        if (Settings.ExplodeTrits) {
            //  AddSemanticController filth = GetComponent<AddSemanticController>();

            //  data1 = Items.NewData(new GameObject(), filth.a1);
            //  data2 = Items.NewData(new GameObject(), filth.a2);

            OpList[0].material.color = outlineColorList[2];
            //  set.data2 = data2;

            // adderLevel = 0;
            // adderTrit1 = data1.tritArr[adderLevel];
            // adderTrit2 = data2.tritArr[adderLevel];

            Adder(System.Convert.ToInt16((float)(Settings.countDown) * .5f));
            throw new System.NotImplementedException();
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

    void Adder(int passInt) {

    }

    void MathlessAdder() {

    }


}

