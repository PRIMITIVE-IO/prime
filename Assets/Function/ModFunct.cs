using UnityEngine;
using System.Collections;

public class ModFunct : Function {
    
    Ring ring2;
    Ring ring1;


    // Multiplying Vars;    
    DataCont data1;
    DataCont data2;
    Trit checkTrit;
    int checkLevel;

    // INIT Functions;
    void Awake() {
        Waypoint retWay = Items.NewWaypoint(true, "U");
        AddWaypoint(retWay, Vector3.zero, "I"); // point for return Var;
        returnWP = retWay;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, -Settings.varD1), "I"); // point for modding Var;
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
        float slashW = .5f;
        float slashH = 3f;
        float slashL = 1.5f;
        float modR = .5f;

        Polygon mod = Items.NewPoly();
        mod.DrawCirc(modR, 1f);
        mod.transform.parent = transform;
        mod.transform.localPosition = new Vector3(slashH-modR*.5f, 0f, -Settings.varD1 * .5f+1f);
        OpList.Add(mod.rend);

        mod = Items.NewPoly();
        mod.DrawCirc(modR, 1f);
        mod.transform.parent = transform;
        mod.transform.localPosition = new Vector3(-slashH + modR * .5f, 0f, -Settings.varD1 * .5f - 1f);
        OpList.Add(mod.rend);

        Polygon slash = Items.NewPoly();
        slash.transform.parent = transform;
        
        Vector3[] vecArr = new Vector3[4] { new Vector3(slashH, 0f,-slashL + slashW) , new Vector3(slashH, 0f, -slashL - slashW), new Vector3(-slashH, 0f, slashL - slashW), new Vector3(-slashH, 0f, slashL + slashW) };
        int[] indList = new int[6] { 0,1,2,2,3,0};

        slash.Draw3DPoly(vecArr, indList);
        slash.transform.localPosition = new Vector3(0f,0f,-Settings.varD1*.5f);
        OpList.Add(slash.rend);

        ring1 = Items.NewRing();
        ring1.transform.parent = transform;
        ring1.transform.localPosition = new Vector3(0f, .5f, 0f);
        machineModels.Add(ring1.rend);
        ring1.transform.Translate(Vector3.up * .5f);
        
        ring2 = Items.NewRing();
        ring2.transform.parent = transform;
        ring2.transform.localPosition = new Vector3(0f, .5f, -Settings.varD1);
        machineModels.Add(ring2.rend);
        ring2.transform.Translate(Vector3.up * .5f);



        base.DrawMachinery();
    }

    public override bool Solve() {
        if (!base.Solve()) {
            return false;
        }

        // start adding function -> AND and SET and CARRY;
        data1 = (DataCont)inputWPs[0].passenger;
        data2 = (DataCont)inputWPs[1].passenger;

        OpList[0].material.color = outlineColorList[2];

        return true;

    }

    // Animation Functions;
    void Checker(int passCD) {
        if (checkLevel == data2.tritArr.Count - 1) {
            // last bit in Checking process -> V2 is base 2 -> merge;
            return;
        }

        //CHECK;
        if (ring1.Check(checkTrit) == 1) {
        }


        // raise level of Ring;
        StartCoroutine(Rise(passCD));
    }

    IEnumerator Rise(int passCD) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            ring1.transform.position = Vector3.Lerp(ring1.transform.position, checkTrit.transform.position, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete: check next level;
        checkLevel++;
        checkTrit = data2.tritArr[checkLevel];

        ring1.transform.position = checkTrit.transform.position;
        Checker(passCD);
    }

}
