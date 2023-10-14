using UnityEngine;
using Vector;

namespace Function.Machine
{
    public class Carry : MonoBehaviour {

        int carryInd;
        GameObject Var1;
        DataVec data1;

        public void CarryBit(Trit trit1) {
            // CARRIES INSTANTANEOUSLY - Fix;

            // check bit above;
            Var1 = trit1.transform.parent.gameObject;
            data1 = Var1.transform.GetComponent<DataVec>();
            carryInd = data1.tritArr.IndexOf(trit1);

            trit1.SetState(0, Settings.realCountDown); // switch off 1st carried bit;
            trit1.SetData();

            if (carryInd == data1.tritArr.Count - 1)
                data1.AddTrit(0); // create bit and turn on;

            Trit nextTrit = data1.tritArr[carryInd + 1];

            if (nextTrit.state == 1)
                CarryBit(nextTrit); // if bit above is on -> shut off bit 1 and carry to next;		
            else {
                // set next bit to 1;
                nextTrit.SetState(1, Settings.realCountDown);
                nextTrit.SetData();
            }
        }
    }
}
