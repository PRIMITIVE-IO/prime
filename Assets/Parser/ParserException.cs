using System;
using Antlr4.Runtime;

namespace Parser
{
    public class ParserException : Exception
    {
        ParserException()
        {
        }

        public ParserException(string message) : base("Error! " + message)
        {
        }
    }

    public class LexerErrorListener : IAntlrErrorListener<int>
    {
        public static LexerErrorListener INSTANCE = new();

        string type = "lexer error! ";

        public void SyntaxError(IRecognizer recognizer, int offendingSymbol, int line, int charPositionInLine, string msg,
            RecognitionException e)
        {
            throw new ParserException(type + "line " + line + ":" + charPositionInLine + " " + msg);
        }
    }

    public class ParserErrorListener : IAntlrErrorListener<IToken>
    {
        public static ParserErrorListener INSTANCE = new();

        string type = "parser error! ";


        public void SyntaxError(IRecognizer recognizer, IToken offendingSymbol, int line, int charPositionInLine,
            string msg, RecognitionException e)
        {
            throw new ParserException(type + "line " + line + ":" + charPositionInLine + " " + msg);
        }
    }
}