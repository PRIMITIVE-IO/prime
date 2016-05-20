using UnityEngine;
using System.Collections;
using System.Collections.Generic;

//
//  NOTE: SUBFUNCT IS CURRENTLY A CLONE OF ADDFUNCT.
//
//
//

public class SubGC : ExprListGC {

    // Persistent Objects;
    GameObject subtractor;
    public Set set;
    public Carry carry;

    // Adding Vars;    
    //  DataVec data1;
    //  DataVec data2;
    //  Trit adderTrit1;
    //  Trit adderTrit2;
    //   int adderLevel;

    // INIT Functions;
    public SubGC() {
        backType = 2;


    }

    protected override void BuildWPsAndLinks() {
        Waypoint retWay = Items.NewWaypoint(true, "U", false);
        AddWaypoint(retWay, Vector3.zero, "I"); // point for return Var;
        returnWP = retWay;
        AddWaypoint(Items.NewWaypoint(true, "I", false), new Vector3(0f, 0f, -Settings.varD1), "I"); // point for adding Var;

        StraightLink sL = Items.NewStraightLink(returnWP, inputWPs[1], wpsAndLinksGO.transform);
        internalLinks.Add(sL);
        sL.Show(false, false);
        inputWPs[1].myReceiveLink = sL;

        sL = Items.NewStraightLink(returnWP, inputWPs[1], wpsAndLinksGO.transform);
        shiftLinks.Add(sL);
        sL.Show(false, false);

    }

    public override void DrawMachinery() {
        subtractor = DrawSubtractor(Settings.varD1);
        subtractor.transform.localPosition = Vector3.zero;
        machineModels.Add(set.ring1);
        machineModels.Add(set.arrow);
        base.DrawMachinery();
    }

    GameObject DrawSubtractor(float varD1) {
        GameObject newSubtractor = new GameObject();
        newSubtractor.name = "Subtractor";

        Polygon min = Items.NewPoly(false);
        min.DrawLine(new Vector3[2] { new Vector3(0f, 0f, -2f * Settings.globalScale), new Vector3(0f, 0f, 2f * Settings.globalScale) }, .6f * Settings.globalScale, false, 2);
        min.colorList = new Color[5] { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };
        min.transform.SetParent(newSubtractor.transform, false);
        min.transform.Translate(Vector3.back * varD1 * .5f);
        min.transform.Translate(Vector3.up * Settings.globalScale * .5f);
        OpList.Add(min);

        // draw SET <=();
        GameObject setGO = new GameObject();
        setGO.name = "Set";
        set = (Set)setGO.AddComponent<Set>();
        set.transform.SetParent(newSubtractor.transform, false);

        // draw CARRIER;
        GameObject borrowerGO = new GameObject();
        borrowerGO.name = "Borrower";
        borrowerGO.transform.SetParent(newSubtractor.transform, false);
        carry = borrowerGO.AddComponent<Carry>();
        carry.transform.Translate(Vector3.forward * varD1 * .5f);
        set.carry = carry;

        // set parent not set. this is temp
        //set.parent = this;

        newSubtractor.transform.SetParent(baseGO.transform, false);
        return newSubtractor;
    }

    // ACTION Functions;
    public override IEnumerator GraphicalSolve(params int[] values) {
        if (Settings.ExplodeTrits) {
            OpList[0].colorList[2] = outlineColorList[2];
            OpList[0].SetState(2, 0);
            //   set.data2 = data2;

            // adderLevel = 0;
            //adderTrit1 = data1.tritArr[adderLevel];
            // adderTrit2 = data2.tritArr[adderLevel];

            Subtractor(System.Convert.ToInt16((float)(Settings.countDown) * .5f));

        }

        StartCoroutine(SetState(2, Settings.realCountDown));
        yield return null;

    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        if (Settings.ExplodeTrits) {
            //  AddSC filth = GetComponent<AddSC>();

            //  data1 = Items.NewData(new GameObject(), filth.a1);
            //  data2 = Items.NewData(new GameObject(), filth.a2);

            OpList[0].colorList[2] = outlineColorList[2];
            OpList[0].SetState(2, 0);
            //  set.data2 = data2;

            // adderLevel = 0;
            // adderTrit1 = data1.tritArr[adderLevel];
            // adderTrit2 = data2.tritArr[adderLevel];

            Subtractor(System.Convert.ToInt16((float)(Settings.countDown) * .5f));
            throw new System.NotImplementedException();
        }
        StartCoroutine(SetState(1, Settings.realCountDown));
        yield return null;

    }

    void Subtractor(int passInt) {

    }

    void MathlessSubtractor() {

    }


}

