using System;
using System.Collections.Generic;

namespace RTemplates.Core.Lexing
{
    /// <summary>
    /// Maps UTF-16 offsets in one source to the lexer's line and column coordinates.
    /// </summary>
    internal sealed class SourceMap
    {
        private readonly string? _path;
        private readonly int _length;
        private readonly int[] _lineStarts;

        /// <summary>
        /// Indexes the line starts of an unchanged source.
        /// </summary>
        internal SourceMap(string source, string? path)
        {
            _path = path;
            _length = source.Length;
            var starts = new List<int> { 0 };
            for (var index = 0; index < source.Length; index++)
            {
                if (source[index] == '\n')
                    starts.Add(index + 1);
            }
            _lineStarts = starts.ToArray();
        }

        /// <summary>
        /// Resolves an offset and length in the original source.
        /// </summary>
        internal SourceLocation Locate(int offset, int length = 0)
        {
            if (offset < 0 || offset > _length || length < 0 || length > _length - offset)
                throw new ArgumentOutOfRangeException(nameof(offset));
            var lineIndex = Array.BinarySearch(_lineStarts, offset);
            if (lineIndex < 0)
                lineIndex = ~lineIndex - 1;
            return new SourceLocation(_path, offset, lineIndex + 1, offset - _lineStarts[lineIndex] + 1, length);
        }
    }
}
