using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public struct FunctParam {
    // Parameters required to build a function;
    public string name;
    public int parentInd;
    public string addType;
    public int wpInd;
    public FunctParam(string passName, int passParentInd, string passAddType, int passWPInd) {
        addType = passAddType;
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

    // Animation vars;    
    float currLerp = 0f; // reference for LFC function;
    int currCD = 0;

    // Calibration vars;
    float stackD = 3f;
    float firstFunctDrop = 15f;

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
            loadList.Add(new FunctParam(functLine[0], int.Parse(functLine[1]), functLine[2], int.Parse(functLine[3])));
            functBlock = StringParse.ChopLine(functBlock);
        }

        LoadFunction(loadList);
    }

    void LoadFunction(List<FunctParam> loadList) {
        foreach (FunctParam loadF in loadList) {
            if (loadF.addType == "U") {
                // create and add function to parent function at waypoint type Return;
                AddFunct(Items.NewFunct(loadF.name, baseFC), SubFunctList[loadF.parentInd], SubFunctList[loadF.parentInd].returnWP);
            }
            else if (loadF.addType == "I") {
                // create and add function to parent function at waypoint type Input;
                AddFunct(Items.NewFunct(loadF.name, baseFC), SubFunctList[loadF.parentInd], SubFunctList[loadF.parentInd].inputWPs[loadF.wpInd]);
            }
            else if (loadF.addType == "O") {
                // create and add function to parent function at waypoint type Route;
                AddFunct(Items.NewFunct(loadF.name, baseFC), SubFunctList[loadF.parentInd], SubFunctList[loadF.parentInd].routingWPs[loadF.wpInd]);
            }
            else if (loadF.addType == "Data") {
                // Add a data container with a value to specified waypoint;
                AddData(Items.NewData(int.Parse(loadF.name)), SubFunctList[loadF.parentInd], SubFunctList[loadF.parentInd].inputWPs[loadF.wpInd]);
            }
        }
        // on load -> comb all of the sub functions;
        Comb();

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
        newFunctC.Comb();
        newFunctC.ShowAll(exp);

        // find all comparatives and create paths;
        foreach (Function funct2 in SubFunctList) {
            if (funct2.name == "COMP") {
                Comparative testComp = (Comparative)funct2;
                foreach (Link path in testComp.paths) {
                    StartCoroutine(path.UpdateLink());
                }
            }
        }

        // set explosion state based on base fC;
        newFunctC.ioFunct.StartCoroutine(newFunctC.ioFunct.ExpandInps(false, 0));
        newFunctC.StartCoroutine(newFunctC.Explode(exp, false, 0));

        // animate the stacked position of clone;
        StartCoroutine(StackExpand(Settings.countDown));

        return newFunctC;
    }

    void Comb() {
        // go through function list and space out accordingly;
        foreach (Function funct in SubFunctList) {
            switch (funct.name) {
                case "IO":
                    // space top child down - create link;
                    Function topFunct = (Function)ioFunct.inputs[0].transform.GetComponent<Function>();
                    topFunct.transform.localPosition = new Vector3(0f, 0f, -firstFunctDrop);
                    topFunct.localHomePos = topFunct.transform.localPosition;

                    // add link;
                    Link newLink = Items.NewLink(baseFC);
                    topFunct.returnLink = newLink;
                    newLink.Blocked = true;
                    if (topFunct.name == "ADD" || topFunct.name == "MULT" || topFunct.name == "MOD") {
                        newLink.LinkAB(topFunct, topFunct.inputWPs[0], ioFunct, ioFunct.returnWP);
                    }
                    else if (topFunct.name == "COMP") {
                        newLink.LinkAB(topFunct, topFunct.returnWP, ioFunct, ioFunct.returnWP);
                    }

                    if (baseFC) {
                        newLink.gameObject.SetActive(false);  // hide links at base level;
                    }
                    break;
                case "COMP":
                    // comb comp inputs so they don't interfere;
                    Comparative compF = (Comparative)funct;
                    foreach (Function child in compF.inputs) {
                        // go through each of the existing feeder functions;
                        foreach (Waypoint rout in compF.routingWPs) {
                            if (child.returnToWP == rout) {
                                child.transform.Translate(Vector3.back * 10f, Space.Self);
                                child.localHomePos = child.transform.localPosition;
                            }
                        }
                    }

                    // establish path links;
                    foreach (Link link in compF.paths) {
                        link.StartCoroutine(link.UpdateLink());
                        if (baseFC) {
                            link.gameObject.SetActive(false); // hide links at base level;
                        }
                    }
                    break;
                default:
                    break;
            }
        }
    }

    public void AddFunct(Function passFunct, Function attachTo, Waypoint attachWP) {
        SubFunctList.Add(passFunct);
        passFunct.transform.rotation = transform.rotation;
        
        if (passFunct.name == "CALL") {
            // attach and wait for IOLink to establish connection;
            passFunct.AttachTo(attachTo, attachWP);
            parentMem.callFuncts.Add((CallFunct)passFunct);
        }
        else {
            if (attachTo.name == "CALL") {

            }
            else {
                passFunct.ConnectTo(attachTo, attachWP);
            }
        }
    }

    void AddData(DataCont data, Function funct, Waypoint way) {
        way.ReceiveData(data, 0);
        funct.KillLink(way); // kill the input link that data is landing on;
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

    public IEnumerator Explode(bool passExp, bool upMem, int passCD) {
        exp = passExp;
        currCD = passCD;
        if (exp) {
            ShowAll(true); // show on explode;
            parentMem.allColapse = false;
        }
        else {
            parentMem.CheckAllCollapse();
        }

        // explode all sub functions;
        foreach (Function funct in SubFunctList) {
            funct.StartCoroutine(funct.Explode(passExp, passCD));
        }

        // check if mem needs updating and perform update on inputs / explode stack fC's
        if (ioFunct && upMem) {
            ioFunct.StartCoroutine(ioFunct.ExpandInps(passExp, passCD));
            foreach (FunctCont fc in FunctStack) {
                fc.StartCoroutine(fc.Explode(passExp, upMem, passCD));
            }
            parentMem.StartCoroutine(parentMem.Fan(passCD));
        }

        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            Exploder(1f / ii);
            yield return new WaitForFixedUpdate();
        }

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
                    Vector3 ioRouPos = ioFunct.routingWPs[0].transform.position;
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
            }
        }

        // update IO input links;
        foreach (Link link in ioFunct.InpLinks) {
            StartCoroutine(link.UpdateLink());
        }

        // update all call function routes to other IO's
        foreach (CallFunct callF in ioFunct.CallerList) {
            callF.UpdateRoute();
        }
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
        bool currExp = exp;
        int storeCD = currCD;
        float storeLerp = currLerp;
        StartCoroutine(Explode(true, false, 0));

        // save current orientation then set to 0;
        Quaternion curr = transform.rotation;
        transform.rotation = Quaternion.Euler(Vector3.zero);

        // create bounds for exploded functionC centered at io position;
        Bounds bounds = new Bounds(ioFunct.transform.position, Vector3.zero);
        Bounds prevB;
        foreach (Function funct in SubFunctList) {
            prevB = bounds;
            if (funct.boundingBox) {
                bounds.Encapsulate(funct.boundingBox.rend.bounds);
            }
            bounds.Encapsulate(prevB);
        }

        // reset orientation;
        transform.rotation = curr;

        // if function was mid animation -> continue animation / else fully set;
        if (storeCD > 0) {
            Exploder(storeLerp);
            StartCoroutine(Explode(currExp, false, storeCD));
        }
        else {
            StartCoroutine(Explode(currExp, false, 0));
        }

        H = bounds.size.z + 10f; // add the hight of the stowed function return WP;

        return H;
    }
}
