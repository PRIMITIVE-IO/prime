using UnityEngine;
using System.Collections;

public class GearInput : MonoBehaviour {
    ProgramSemanticController program;

    Ray ray;
    RaycastHit hit;
    public IOFunct hovTarget;
    int holdCount = 0;
    int upCount = 0;
    int downCount = 0;

    Main main;

    void Awake() {
        Parser p = new Parser(AndroidLoader.file, false);
    }

    void Update() {

        ray = new Ray(main.cam.transform.position, main.cam.transform.TransformDirection(Vector3.forward));

        if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
            if (hit.transform.tag == "BOUNDINGBOX")
                main.HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else {
            if (hovTarget) {
                // ray has passed out of hov Target -> de-highlight;                
                int resetState = 1;
                if (hovTarget.parentFunctCont.inactive)
                    resetState = 3;
                hovTarget.parentFunctCont.Highlight(resetState);
                hovTarget = null;
            }
        }

        // Menu and Theme Toggle for Gear;
        if (Input.GetMouseButtonDown(0) && !main.MM.shown)
            main.InputHandler(0);

        if (Input.GetKeyDown(KeyCode.Escape))
            main.InputHandler(1);

        if (Input.GetMouseButton(0))
            holdCount++;
        else
            holdCount = 0;

        if (holdCount > 50) {
            if (!program.executing && program.ExecutionStack.Count > 0) {
                program.ClearInstances(false);
                foreach (Breadcrumbs bC in program.ExecutionStack)
                    Destroy(bC.Clock);
                program.ExecutionStack.Clear();
            }
            else
                main.MM.Show(!main.MM.shown);
            holdCount = 0;
            return;
        }

        if (Input.GetAxis("Mouse Y") > 0f)
            upCount++;
        else
            upCount = 0;

        if (Input.GetAxis("Mouse Y") < 0f)
            downCount++;
        else
            downCount = 0;

        if (upCount > 5) {
            if (main.MM.shown)
                main.InputHandler(1);
            upCount = 0;
        }

        if (downCount > 5) {
            if (main.MM.shown)
                main.InputHandler(0);
            downCount = 0;
        }
    }

}
