using UnityEngine;
using System.Collections;

public class ModGC : ExprListGC {

    Socket ring2;
    // Socket ring1;

    // Multiplying Vars;    
    //   DataVec data1;
    //   DataVec data2;
    //   Trit checkTrit;
    //  int checkLevel;

    // INIT Functions;

    public ModGC() {
        backType = 2;
        
    }

    protected override void BuildWPsAndLinks() {
        Waypoint retWay = Items.NewWaypoint(true, "U", false);
        AddWaypoint(retWay, Vector3.zero, "I"); // point for return Var;
        returnWP = retWay;
        AddWaypoint(Items.NewWaypoint(true, "I", false), new Vector3(0f, 0f, -Settings.varD1), "I"); // point for modding Var;

        StraightLink sL = Items.NewStraightLink(returnWP, inputWPs[1], wpsAndLinksGO.transform);
        internalLinks.Add(sL);
        sL.Show(false, false);
        inputWPs[1].myReceiveLink = sL;

        sL = Items.NewStraightLink(returnWP, inputWPs[1], wpsAndLinksGO.transform);
        shiftLinks.Add(sL);
        sL.Show(false, false);

    }

    public override void DrawMachinery() {
        float slashW = .5f * Settings.globalScale;
        float slashH = 3f * Settings.globalScale;
        float slashL = 1.5f * Settings.globalScale;
        float modR = .5f * Settings.globalScale;

        Polygon mod = Items.NewPoly(false);
        mod.DrawCirc(modR, 1f, 0f);
        mod.transform.SetParent(baseGO.transform, false);
        mod.transform.localPosition = new Vector3(slashH - modR * .5f, .5f * Settings.globalScale, -Settings.varD1 * .5f + 1f * Settings.globalScale);
        OpList.Add(mod);

        mod = Items.NewPoly(false);
        mod.DrawCirc(modR, 1f, 0f);
        mod.transform.SetParent(baseGO.transform, false);
        mod.transform.localPosition = new Vector3(-slashH + modR * .5f, .5f * Settings.globalScale, -Settings.varD1 * .5f - 1f * Settings.globalScale);
        OpList.Add(mod);

        Polygon slash = Items.NewPoly(false);
        slash.transform.SetParent(baseGO.transform, false);

        Vector3[] vecArr = new Vector3[4] { new Vector3(slashH, 0f, -slashL + slashW), new Vector3(slashH, 0f, -slashL - slashW), new Vector3(-slashH, 0f, slashL - slashW), new Vector3(-slashH, 0f, slashL + slashW) };
        int[] indList = new int[6] { 0, 1, 2, 2, 3, 0 };

        slash.Draw3DPoly(vecArr, indList);
        slash.transform.localPosition = new Vector3(0f, .5f * Settings.globalScale, -Settings.varD1 * .5f);
        OpList.Add(slash);

        /*
        ring1 = Items.NewSocket();
        ring1.transform.SetParent(graphicalGO.transform;
        ring1.transform.localPosition = new Vector3(0f, .5f * Settings.globalScale, 0f);
        machineModels.Add(ring1.rend);
        ring1.transform.Translate(Vector3.up * .5f * Settings.globalScale);
        */

        ring2 = Items.NewSocket();
        ring2.transform.SetParent(baseGO.transform, false);
        ring2.transform.localPosition = new Vector3(0f, 0f, -Settings.varD1);
        machineModels.Add(ring2);

        base.DrawMachinery();
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        OpList[0].colorList[2] = outlineColorList[2];
        OpList[0].SetState(2, 0);
        yield return null;
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        yield return new WaitForSeconds(1);
    }

    // Animation Functions;
    void Checker(int passCD) {
        /*
        if (data1) {


        }

        if (checkLevel == data2.tritArr.Count - 1) {
            // last bit in Checking process -> V2 is base 2 -> merge;
            return;
        }

        //CHECK;
        if (ring1.Check(checkTrit) == 1) {
        }


        // raise level of Ring;
        StartCoroutine(Rise(passCD));
        */
    }

    IEnumerator Rise(int passCD) {
        // animate;
        /*
        for (int ii = passCD; ii > 1; ii--) {
            ring1.transform.position = Vector3.Lerp(ring1.transform.position, checkTrit.transform.position, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete: check next level;
        checkLevel++;
        checkTrit = data2.tritArr[checkLevel];

        ring1.transform.position = checkTrit.transform.position;
        Checker(passCD);
        */
        yield return null;
    }

}
