using System;
using System.Globalization;

namespace RTemplates.Core
{
    [Serializable]
    public class TemplateParseException : Exception
    {
        public int Position { get; }

        public TemplateParseException(string message, int pos) : base(message)
        {
            Position = pos;
        }

        public TemplateParseException(string message, int pos, Exception ex) : base(message, ex)
        {
            Position = pos;
        }

        public override string ToString()
        {
            var text = string.Format(CultureInfo.CurrentCulture, "{0} (at index {1})", Message, Position);

            if (InnerException != null)
            {
                text = $"{text} ---> {InnerException}{Environment.NewLine}   --- End of inner exception stack trace ---";
            }

            if (StackTrace != null)
            {
                text = $"{text}{Environment.NewLine}{StackTrace}";
            }

            return text;
        }
    }
}