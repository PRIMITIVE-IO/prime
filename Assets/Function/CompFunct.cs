using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CompFunct : Function {

    // Persistent Objects;
    Comparer comparer;

    // Comparing Vars;
    DataVec data1;
    DataVec data2;
    int answer = -3;
    Trit compTrit1;
    Trit compTrit2;
    int compLevel;

    // Calibration Vars;
    float varD1 = 15f * Settings.globalScale;

    // Skeleton Vars;
    float x1;
    // float x2;
    float x3;
    float y1;
    float y2;
    //   float y3;
    //  float y4;

    // INIT Functions;
    protected new void Awake() {
        SetMain = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        backType = 3;
        x1 = varD1 * .5f * Mathf.Sqrt(2f);
        y1 = -varD1 * .5f * Mathf.Sqrt(2f);
        y2 = -varD1 * Mathf.Sqrt(2f);
        x3 = x1 * 2f;

        //  x2 = x1 * 1.4f;
        //    y3 = y1 - (x2 - x1);
        //   y4 = y2 - y3;

        float dropD = 10f * Settings.globalScale;

        // add waypoints;
        AddWaypoint(Items.NewWaypoint(true, "U"), Vector3.zero, "U"); // point for return Var;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(-x3, 0f, y1), "I"); // point for LHS Comp;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(x3, 0f, y1), "I"); // point for RHS Comp;

        AddWaypoint(Items.NewWaypoint(false, "O"), new Vector3(-x1, 0f, y1), "O"); // point for LHS path;
        AddWaypoint(Items.NewWaypoint(false, "O"), new Vector3(x1, 0f, y1), "O"); // point for RHS path;

        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(-x1, 0f, y1 - dropD), "I"); // point for LHS input;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(x1, 0f, y1 - dropD), "I"); // point for RHS input;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, y2), "I"); // point for Equal input;

        totalInp = 2;

        // 0 center -> left;
        StraightLink intLink = Items.NewStraightLink(returnWP, routingWPs[0], transform);
        internalLinks.Add(intLink);
        routingWPs[0].myReceiveLink = intLink;
        routingWPs[0].mySendLinks.Add(intLink);

        // 1 center -> right;
        intLink = Items.NewStraightLink(returnWP, routingWPs[1], transform);
        internalLinks.Add(intLink);
        routingWPs[1].myReceiveLink = intLink;
        routingWPs[1].mySendLinks.Add(intLink);

        // 2 left -> inp0;
        intLink = Items.NewStraightLink(routingWPs[0], inputWPs[0], transform);
        internalLinks.Add(intLink);
        inputWPs[0].myReceiveLink = intLink;
        inputWPs[0].mySendLinks.Add(intLink);

        // 3 left -> inp2;
        intLink = Items.NewStraightLink(routingWPs[0], inputWPs[2], transform);
        internalLinks.Add(intLink);
        inputWPs[2].myReceiveLink = intLink;
        inputWPs[2].mySendLinks.Add(intLink);

        // 4 right -> inp1;
        intLink = Items.NewStraightLink(routingWPs[1], inputWPs[1], transform);
        internalLinks.Add(intLink);
        inputWPs[1].myReceiveLink = intLink;
        inputWPs[1].mySendLinks.Add(intLink);

        // 5 right -> inp3;
        intLink = Items.NewStraightLink(routingWPs[1], inputWPs[3], transform);
        internalLinks.Add(intLink);
        inputWPs[3].myReceiveLink = intLink;
        inputWPs[3].mySendLinks.Add(intLink);

        // 6 center -> low center;
        intLink = Items.NewStraightLink(returnWP, inputWPs[4], transform);
        internalLinks.Add(intLink);
        inputWPs[4].myReceiveLink = intLink;
        inputWPs[4].mySendLinks.Add(intLink);

        returnWP.Show(true, false, true);
    }

    public override void DrawMachinery() {
        // COMPARER;
        GameObject comparerGO = new GameObject();
        comparerGO.name = "Comparer";
        comparerGO.transform.parent = graphicalGO.transform;
        comparer = comparerGO.AddComponent<Comparer>();
        comparer.DrawComparer(routingWPs[0].transform.localPosition.x, inputWPs[0].transform.localPosition.x);
        comparer.transform.localPosition = new Vector3(inputWPs[0].transform.localPosition.x, .5f * Settings.globalScale, inputWPs[0].transform.localPosition.z);

        OpList.Add(comparer.topEq.rend);
        OpList.Add(comparer.botEq.rend);

        machineModels.Add(comparer.ring1.rend);
        machineModels.Add(comparer.ring2.rend);
        machineModels.Add(comparer.eqBack.rend);

        base.DrawMachinery();
    }

    // ACTION Functions;
    public override IEnumerator GraphicalSolve(params int[] values) {
        //if (!called)
        //    StartCoroutine(Cycle());
        //called = true;
        StartCoroutine(SetState(2, Settings.realCountDown));
        yield return null;
        //SetColor()
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        if (Settings.ExplodeTrits) {
            // int passCD = System.Convert.ToInt16((float)(Settings.countDown) * .5f);

            CompSemanticController compSem = GetComponent<CompSemanticController>();

            data1 = Items.NewData(new GameObject(), compSem.c1);
            data2 = Items.NewData(new GameObject(), compSem.c2);

            compLevel = 0;
            compTrit1 = data1.tritArr[compLevel];
            compTrit2 = data2.tritArr[compLevel];

            Comparer(System.Convert.ToInt16((float)(Settings.countDown) * .5f));

            //#warning not working.
            //        cycling = false;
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

    public void OpenChannel(int passAnswer) {
        int channel = 4;
        switch (passAnswer) {
            case -1: // left;
                channel = 2;
                break;
            case 1: // right;
                channel = 3;
                break;
            default: // equal;
                channel = 4;
                break;
        }

        // "OPEN" winning channel to send var through;
        if (inputWPs[channel].childFunct) {
            if (inputWPs[channel].childFunct.GetComponent<Function>()) {
                //inputWPs[channel].childFunct.GetComponent<Function>().HoldChildren(false);
                inputWPs[channel].childFunct = null;
            }
        }


        StartCoroutine(Cycle());
    }

    void Comparer(int passCD) {
        // Compare current level of trits and raise to next level until top;
        answer = comparer.Compare(compTrit1, compTrit2);

        compLevel++;
        if (compLevel == data1.tritArr.Count || compLevel == data2.tritArr.Count) {
            // last bit in comp process;
            if (compLevel == data1.tritArr.Count && compLevel != data2.tritArr.Count) {
                // left side is larger;
                comparer.ring1.rend.material.color = Settings.onColor;
                answer = -1;
            }
            else if (compLevel != data1.tritArr.Count && compLevel == data2.tritArr.Count) {
                // right side is larger;
                comparer.ring2.rend.material.color = Settings.onColor;
                answer = 1;
            }
            else {
                // equal;
                comparer.ring1.rend.material.color = Settings.onColor;
                comparer.ring2.rend.material.color = Settings.onColor;
                comparer.eqBack.rend.material.color = Settings.onColor;
            }
            comparer.SetEq(answer);
            OpenChannel(answer);
            return;
        }

        // raise level of Comparer;
        if (data1.tritArr.Count > compLevel && data2.tritArr.Count > compLevel) {
            compTrit1 = data1.tritArr[compLevel];
            compTrit2 = data2.tritArr[compLevel];
            StartCoroutine(Rise(passCD));
        }
    }

    public override void Select(bool select) {
        base.Select(select);


    }

    // ANIMATION Functions;
    IEnumerator Rise(int passCD) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            comparer.transform.position = Vector3.Lerp(comparer.transform.position, compTrit1.transform.position, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete: comp next level;
        comparer.transform.position = compTrit1.transform.position;
        Comparer(passCD);
    }

}
