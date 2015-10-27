using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public struct FunctParam {
    // Parameters required to build a function;
    public string name;
    public int parentInd;
    public int wpInd;
    public FunctParam(string passName, int passParentInd, int passWPInd) {
        name = passName;
        parentInd = passParentInd;
        wpInd = passWPInd;
    }
}

/* FUNCTION CONTAINER is a container for sets of Functions;
 * Total height and position of IO function is controlled. 
 * Organizes functions in patterend arrangement;
 * Cloned fC's are stacked on one another to simulate call stacks in functional or OOP;
 */

public class FunctCont : MonoBehaviour {

    // Persistent Objects;
    public List<Function> SubFunctList = new List<Function>(); // all functions in fC;
    public List<FunctCont> FunctStack = new List<FunctCont>(); // call stack of clone fCs;
    public FunctCont parentFC; // if cloned -> base fC;
    public Membrane parentMem; // if cloned -> base mem;
    public OBJ parentObj;
    public IOFunct ioFunct;

    // State vars;
    int state;
    public bool exp = false; // functionC is collapsed or exploded;
    public bool baseFC;
    float H; // height of function (z);
    bool hDet = false;

    // Animation vars;    
    float currLerp = 0f; // reference for LFC function;
    int currCD = 0;
    Coroutine Exploding;
    bool pauseExp;
    float pauseLerp;
    int pauseCD;

    // Calibration vars;
    float stackD = 3f;

    // INIT Functions;
    void Start() {
        // activate or deactivate waypoints on start;
        if (baseFC) {
            foreach (Function funct in SubFunctList) {
                foreach (Waypoint way in funct.inputWPs) {
                    if (way.hasHandles) {
                        way.Show(true, !baseFC, false);
                    }
                }
                if (funct.returnWP.hasHandles) {
                    funct.returnWP.Show(true, false, funct.name == "IO");
                }
            }

            // hide all sub functions;
            SetState(1, 0);
            ShowAll(false);
        }

        StartCoroutine(DelayAction());
    }

    IEnumerator DelayAction() {
        yield return new WaitForEndOfFrame();
        // Major Kludge -> adding all waypoint labels at start causes crash somewhere;
        foreach (Function funct in SubFunctList) {
            foreach (Waypoint way in funct.inputWPs) {
                way.AddName();
                if (funct.name == "IO") {
                    way.OrientName(1);
                    way.Show(true, !baseFC, false);
                }
                else {
                    way.OrientName(0);
                }
            }
            funct.returnWP.AddName();
            if (funct.name == "IO") {
                funct.returnWP.OrientName(1);
            }
            else {
                funct.returnWP.OrientName(0);
            }
        }
    }

    public void LoadFunctFromString(string functBlock) {
        // Load function data;
        functBlock = StringParse.ChopLine(functBlock);
        List<FunctParam> loadList = new List<FunctParam>();
        string[] functLine;
        while (functBlock.Contains(",")) {
            functLine = StringParse.ParseFunctParam(StringParse.FirstLine(functBlock));
            loadList.Add(new FunctParam(functLine[0], int.Parse(functLine[1]), int.Parse(functLine[2])));
            functBlock = StringParse.ChopLine(functBlock);
        }

        LoadFunction(loadList);
    }

    void LoadFunction(List<FunctParam> loadList) {
        foreach (FunctParam loadF in loadList) {
            if (StringParse.OnlyNumbers(loadF.name)) {
                // Add a data container with a value to specified waypoint;
                AddData(Items.NewData(int.Parse(loadF.name)), SubFunctList[loadF.parentInd], SubFunctList[loadF.parentInd].inputWPs[loadF.wpInd]);
            }
            else {
                // create and add function to parent function at waypoint type Input;
                AddFunct(Items.NewFunct(loadF.name, baseFC), SubFunctList[loadF.parentInd], SubFunctList[loadF.parentInd].inputWPs[loadF.wpInd]);
            }
        }

    }

    // ACTION Functions;
    public FunctCont Clone() {
        // create clone fC;
        FunctCont newFunctC = Items.NewFunctCont(name + "_" + (FunctStack.Count + 1).ToString(), false);
        newFunctC.transform.parent = parentMem.transform;
        FunctStack.Add(newFunctC);
        newFunctC.parentFC = this;
        newFunctC.parentObj = parentObj;
        newFunctC.parentMem = parentMem;
        newFunctC.transform.parent = transform;
        newFunctC.transform.localPosition = Vector3.zero;
        newFunctC.transform.rotation = transform.rotation;
        newFunctC.ioFunct.transform.localPosition = ioFunct.transform.localPosition;

        // clone each sub function, add, then comb;
        foreach (Function funct in SubFunctList) {
            funct.Clone(newFunctC);
        }

        newFunctC.ShowAll(exp);

        // set explosion state based on base fC;
        newFunctC.ioFunct.StartCoroutine(newFunctC.ioFunct.ExpandInps(false, 0));
        newFunctC.Explode(exp, false, 0,false);

        // animate the stacked position of clone;
        StartCoroutine(StackExpand(Settings.countDown));

        return newFunctC;
    }

    public void AddFunct(Function passFunct, Function attachTo, Waypoint attachWP) {
        SubFunctList.Add(passFunct);
        passFunct.transform.rotation = transform.rotation;

        if (attachTo.name == "CALL") {
            // create input on Call, then attach;
            CallFunct cF = (CallFunct)attachTo;
            attachWP = cF.AddInpWP();
        }

        passFunct.AttachTo(attachTo, attachWP);

        if (passFunct.name == "CALL") {
            // attach and wait for IOLink to establish connection;
            parentMem.callFuncts.Add((CallFunct)passFunct);
        }

    }

    void AddData(DataCont data, Function funct, Waypoint way) {
        if (way.childFunct) {
            way.childFunct.AutoDestroy();
        }
        way.ReceiveData(data, 0);
        //funct.KillLink(way); // kill the input link that data is landing on;
    }

    public void AddIO() {
        // 0 - create IO Function;      
        ioFunct = (IOFunct)Items.NewFunct("IO", baseFC);
        ioFunct.transform.parent = transform;
        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        ioFunct.StartCoroutine(ioFunct.Toggle(true, 0));
        ioFunct.parentFunctCont = this;
        SubFunctList.Add(ioFunct);
    }

    public void SetState(int passState, int passCD) {
        state = passState;
        ioFunct.StartCoroutine(ioFunct.SetState(state, passCD));
    }

    public void Explode(bool passExp, bool upMem, int passCD, bool reExp) {
        exp = passExp;
        currCD = passCD;
        if (exp) {
            ShowAll(true); // show on explode;
        }

        // explode all sub functions;
        if (!reExp) {
            foreach (Function funct in SubFunctList) {
                funct.Explode(passExp, passCD);
            }
        }
        else {
            foreach (Function funct in SubFunctList) {
                funct.ResumeExplode();
            }
        }

        // check if mem needs updating and perform update on inputs / explode stack fC's
        if (ioFunct && upMem) {
            ioFunct.StartCoroutine(ioFunct.ExpandInps(passExp, passCD));
            foreach (FunctCont fc in FunctStack) {
                fc.Explode(passExp, upMem, passCD,reExp);
            }
            parentMem.StartCoroutine(parentMem.Fan(passCD));
        }


        if (passCD > 0) {
            Exploding = StartCoroutine(IExplode(passCD));
        }
        else {
            Exploder(1f);
            if (!exp) {
                ShowAll(false); // hide on collapse;            
            }
        }

    }

    IEnumerator IExplode(int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            currCD = ii;
            Exploder(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        Exploding = null;

        // on complete;
        Exploder(1f);
        if (!exp) {
            ShowAll(false); // hide on collapse;            
        }

    }

    void Exploder(float lerp) {
        currLerp = lerp;
        foreach (Function funct in SubFunctList) {
            if (funct.name != "IO") {
                if (exp) {
                    // set to combed position;
                    funct.transform.localPosition = Vector3.Lerp(funct.transform.localPosition, funct.localHomePos, lerp);
                }
                else {
                    // set to collapsed possition;
                    Vector3 ioRouPos = ioFunct.inputWPs[0].transform.position;
                    funct.transform.position = Vector3.Lerp(funct.transform.position, new Vector3(ioRouPos.x, ioRouPos.y, ioRouPos.z), lerp);
                }
            }

            if (funct.name == "CALL") {
                // update all links as they are always visible;
                foreach (Waypoint wp in funct.inputWPs) {
                    if (wp.myReceiveLink) {
                        wp.myReceiveLink.StartCoroutine(wp.myReceiveLink.UpdateLink());
                    }
                    if (wp.mySendLink) {
                        wp.mySendLink.StartCoroutine(wp.mySendLink.UpdateLink());
                    }
                }
                if (funct.returnWP.myReceiveLink) {
                    funct.returnWP.myReceiveLink.StartCoroutine(funct.returnWP.myReceiveLink.UpdateLink());
                }
                if (funct.returnWP.mySendLink) {
                    funct.returnWP.mySendLink.StartCoroutine(funct.returnWP.myReceiveLink.UpdateLink());
                }
            }
        }

        // update IO input links;
        foreach (Link link in ioFunct.InpLinks) {
            link.StartCoroutine(link.UpdateLink());
        }

    }

    public void PauseExplode() {
        if (Exploding != null) {
            StopCoroutine(Exploding);
            foreach (Function f in SubFunctList) {
                f.PauseExplode();
            }
        }
        pauseExp = exp;
        pauseCD = currCD;
        pauseLerp = currLerp;
    }

    public void ResumeExplode() {
        Exploder(pauseLerp);
        Explode(pauseExp, false ,pauseCD,true);
    }

    IEnumerator StackExpand(int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            StackExpander((float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        StackExpander(1f);
    }

    void StackExpander(float lerp) {
        // stack cloned fC's at default space;
        int stackCount = 1;
        foreach (FunctCont functC in FunctStack) {
            functC.transform.localPosition = Vector3.Lerp(functC.transform.localPosition, new Vector3(0f, stackCount * stackD, 0f), lerp);
            stackCount++;
        }
    }

    void ShowAll(bool passShown) {
        foreach (Function funct in SubFunctList) {
            if (funct.name != "IO") {
                funct.Show(passShown);
                if (funct.name != "CALL") {
                    // show/hide recievelinks not in CallF's;
                    foreach (Waypoint wp in funct.inputWPs) {
                        if (wp.myReceiveLink) {
                            wp.myReceiveLink.Show(passShown);
                        }
                    }
                }
            }
        }

        foreach (FunctCont fc in FunctStack) {
            foreach (Function funct2 in fc.SubFunctList) {
                funct2.Show(passShown);
            }
        }
    }

    // REFERENCE Functions;
    public float GetFCH() {
        // Gets accurate H info;
        // save current exp and CD -> then fully explode;
        if (hDet) {
            return H;
        }
        PauseExplode();
        Explode(true, false, 0,false);

        float zH = 0f;
        Vector3 temp;
        foreach (Function f in SubFunctList) {
            if (f.name != "IO") {
                temp = ioFunct.transform.InverseTransformPoint(f.transform.position);
                if (temp.z < zH) {
                    zH = temp.z;
                }
            }
        }

        // if function was mid animation -> continue animation / else fully set;
        ResumeExplode();

        H = Mathf.Abs(zH) + 15f; // add the hight of the lowestWP;
        hDet = true;

        return H;

    }

}
