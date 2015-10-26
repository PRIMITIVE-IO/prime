using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Comparative : Function {

    // Persistent Objects;
    Comparer comparer;
    public List<Link> paths = new List<Link>();

    // Comparing Vars;
    DataCont data1;
    DataCont data2;
    int answer;
    Trit compTrit1;
    Trit compTrit2;
    int compLevel;

    // Calibration Vars;
    float varD1 = 15f;

    // Skeleton Vars;
    float x1;
    float x2;
    float x3;
    float y1;
    float y2;
    float y3;
    float y4;

    // INIT Functions;
    void Awake() {
        backType = 1;
        x1 = varD1 * .5f * Mathf.Sqrt(2f);
        y1 = -varD1 * .5f * Mathf.Sqrt(2f);
        y2 = -varD1 * Mathf.Sqrt(2f);
        x3 = x1 * 2f;

        x2 = x1 * 1.4f;
        y3 = y1 - (x2 - x1);
        y4 = y2 - y3;
        x3 = x1 * 2f;

        float dropD = 10f;

        // add waypoints;
        AddWaypoint(Items.NewWaypoint(true, "U"), Vector3.zero, "U"); // point for return Var;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(-x3, 0f, y1), "I"); // point for LHS Comp;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(x3, 0f, y1), "I"); // point for RHS Comp;

        AddWaypoint(Items.NewWaypoint(false, "O"), new Vector3(-x1, 0f, y1), "O"); // point for LHS path;
        AddWaypoint(Items.NewWaypoint(false, "O"), new Vector3(x1, 0f, y1), "O"); // point for RHS path;

        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(-x1, 0f, y1 - dropD), "I"); // point for LHS input;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(x1, 0f, y1 - dropD), "I"); // point for RHS input;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, y2 - dropD), "I"); // point for Equal input;

        totalInp = 2;

        returnWP.Show(true, false, true);
    }

    public override void DrawBase() {
        // draw cube back and outline <>;
        Vector3[] skinCube = new Vector3[4];
        skinCube[0] = Vector3.zero;
        skinCube[1] = new Vector3(x1, 0f, y1);
        skinCube[2] = new Vector3(0f, 0f, y2);
        skinCube[3] = new Vector3(-x1, 0f, y1);
        int[] indList = new int[6] { 0, 1, 2, 0, 2, 3 };

        // draw cube outline;
        Polygon cubeOut = Items.NewPoly();
        if (baseF) {
            cubeOut.DrawLine(skinCube, LW, true);
        }
        else {
            cubeOut.DrawTube(skinCube, LW * .5f, true);
        }
        cubeOut.transform.parent = transform;
        outlineModels.Add(cubeOut.rend);

        // draw cube back;        
        Polygon cube = Items.NewPoly();
        cube.Draw3DPoly(skinCube, indList);
        backModels.Add(cube.rend);
        cube.transform.parent = transform;
        cube.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
        cube.transform.Translate(Vector3.back * LW * .5f);

        // draw outer ( > < ) outline and back;
        float prct = .75f;
        int side = (int)(36 * prct);

        Vector3[] skinR = new Vector3[3 + side];
        skinR[0] = new Vector3(x1, 0f, y1);
        skinR[1] = new Vector3(x2, 0f, y3);

        Polygon flatBaseOutline = Items.NewPoly();
        for (int ii = side - 1; ii >= 0; ii--) {
            skinR[1 + side - ii] = flatBaseOutline.VectArc(varD1 * .5f, ii * 360f / side, prct, -45f, x3, y1);
        }
        skinR[2 + side] = new Vector3(x2, 0f, y4);

        // draw L outline;
        if (baseF) {
            flatBaseOutline.DrawLine(skinR, LW, true);
        }
        else {
            flatBaseOutline.DrawTube(skinR, LW * .5f, true);
        }
        flatBaseOutline.transform.parent = transform;
        outlineModels.Add(flatBaseOutline.rend);

        // draw L back;
        Polygon flatBase = Items.NewPoly();
        flatBase.Draw3DPoly(skinR, flatBase.Delauny2D(skinR));
        backModels.Add(flatBase.rend);
        flatBase.transform.parent = transform;
        flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
        flatBase.transform.Translate(Vector3.right * LW);
        flatBase.transform.Translate(Vector3.back * LW * .5f);

        // more points;
        flatBaseOutline = Items.NewPoly();
        prct = .75f;
        side = (int)(36 * prct);

        Vector3[] skinL = new Vector3[3 + side];
        skinL[0] = new Vector3(-x1, 0f, y1);
        skinL[1] = new Vector3(-x2, 0f, y4);
        for (int ii = side - 1; ii >= 0; ii--) {
            skinL[1 + side - ii] = flatBaseOutline.VectArc(varD1 * .5f, ii * 360f / side, prct, 45f + 90f, -x3, y1);
        }
        skinL[2 + side] = new Vector3(-x2, 0f, y3);

        // draw R outline;
        if (baseF) {
            flatBaseOutline.DrawLine(skinL, LW, true);
        }
        else {
            flatBaseOutline.DrawTube(skinL, LW * .5f, true);
        }
        flatBaseOutline.transform.parent = transform;
        outlineModels.Add(flatBaseOutline.rend);

        // draw R back;
        flatBase = Items.NewPoly();
        flatBase.Draw3DPoly(skinL, flatBase.Delauny2D(skinL));
        backModels.Add(flatBase.rend);
        flatBase.transform.parent = transform;
        flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
        flatBase.transform.Translate(Vector3.left * LW);
        flatBase.transform.Translate(Vector3.back * LW * .5f);

    }

    public override void DrawMachinery() {
        // COMPARER;
        GameObject comparerGO = new GameObject();
        comparerGO.name = "Comparer";
        comparerGO.transform.parent = transform;
        comparer = comparerGO.AddComponent<Comparer>();
        comparer.DrawComparer(routingWPs[0].transform.localPosition.x, inputWPs[0].transform.localPosition.x);
        comparer.transform.localPosition = new Vector3(inputWPs[0].transform.localPosition.x, .5f, inputWPs[0].transform.localPosition.z);

        OpList.Add(comparer.topEq.rend);
        OpList.Add(comparer.botEq.rend);

        machineModels.Add(comparer.ring1.rend);
        machineModels.Add(comparer.ring2.rend);
        machineModels.Add(comparer.eqBack.rend);

        base.DrawMachinery();
    }

    // ACTION Functions;
    public override void Solve() {
        // set up two data's to be compared;
        data1 = (DataCont)varList[0];
        data2 = (DataCont)varList[1];

        compLevel = 0;
        compTrit1 = data1.tritArr[compLevel];
        compTrit2 = data2.tritArr[compLevel];

        // start compare animation;
        Comparer(System.Convert.ToInt32((float)(Settings.countDown) * .5f));
    }

    public override void Return() {
        Link feedScript = null;
        switch (answer) {
            case -1: // left;
                feedScript = (Link)paths[1].transform.GetComponent<Link>();
                break;
            case 1: // right;
                feedScript = (Link)paths[0].transform.GetComponent<Link>();
                break;
            default: // equal;
                feedScript = (Link)paths[2].transform.GetComponent<Link>();
                break;
        }

        // "OPEN" winning channel to send var through;
        feedScript.Blocked = false;
        StartCoroutine(Cycle());
    }

    public void AddReturnRoute(Function returningFunct, Waypoint passWay) {
        // create path for attached function through Comp;
        Link linkCont = Items.NewLink(baseF);
        linkCont.Blocked = true; // block path to be opened later;

        linkCont.LinkAB(returningFunct, passWay, this, returnToWP);
        if (returnToWP.hasHandles) {
            returnToWP.SetToReceive(0);
        }
        linkCont.haveComp = this;
        linkCont.AddWaypoint(returningFunct.returnToWP, 1); // add route WP;
        paths.Add(linkCont);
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
            Return();
            return;
        }

        // raise level of Comparer;
        compTrit1 = data1.tritArr[compLevel];
        compTrit2 = data2.tritArr[compLevel];
        StartCoroutine(Rise(passCD));
    }

    public override void Select(bool select) {
        base.Select(select);

        Waypoint way;
        for (int ii = 0; ii <= 1; ii++) {
            way = inputWPs[ii];
            if (way.labelText && way.myReceiveLink) {
                way.labelText.gameObject.SetActive(select);
                way.myReceiveLink.waypoints[0].labelText.gameObject.SetActive(select);
                if (select) {
                    StartCoroutine(way.myReceiveLink.SetState(2, Settings.countDown));
                    way.myReceiveLink.StartCoroutine(way.myReceiveLink.Blink(Settings.countDown));
                    way.myReceiveLink.transform.localPosition = new Vector3(way.myReceiveLink.transform.localPosition.x, 1f, way.myReceiveLink.transform.localPosition.z);
                }
                else {
                    StartCoroutine(way.myReceiveLink.SetState(1, 0));
                    way.myReceiveLink.transform.localPosition = new Vector3(way.myReceiveLink.transform.localPosition.x, 0f, way.myReceiveLink.transform.localPosition.z);
                }
            }
        }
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
