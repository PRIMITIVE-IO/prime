using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ParserException : Exception
{
    ParserException() { }
    public ParserException(string message) : base("Error! " + message)
    {

    }

}
