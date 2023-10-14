using Items;
using UnityEngine;

/* TRIT is a memory unit of state 1, 0, or -1;
*/

namespace Vector
{
    public class Trit : MonoBehaviour
    {
        // Persistent Vars;
        public DataVec parent;

        // State Vars;
        public int state;
        public bool shown;
        public bool reset;
        public string type;

        // Calibration Vars;

        // ACTION Functions;
        public void SetState(int passState, int passCD)
        {
            state = passState;

            int colInd = passState;
            if (passState == -1)
                colInd = 2;
            else if (passState == -2)
                colInd = 3;

            GetComponent<Polygon>().SetState(colInd, passCD);
        }

        public void ResetColors()
        {
            GetComponent<Polygon>().colorList = new Color[5]
                { Settings.offColor, Settings.posColor, Settings.negColor, Settings.noColor, Color.white };
            GetComponent<Polygon>().SetState(state, 0);
        }

        public void Show(bool passShown)
        {
            shown = passShown;
            gameObject.SetActive(shown);
            if (reset && gameObject.activeInHierarchy)
            {
                SetState(state, 0);
                reset = false;
            }
        }

        public void SetData()
        {
            parent.dataArr[parent.tritArr.IndexOf(this)] = state;
            parent.UpdateLabel();
        }
    }
}