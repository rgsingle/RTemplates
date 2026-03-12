using System;
using System.Collections.Generic;
using System.Text;

namespace RTemplates.Dynamic.SupportedOperands
{
    internal interface INegationSignatures
    {
        void F(int x);
        void F(long x);
        void F(float x);
        void F(double x);
        void F(decimal x);
        void F(int? x);
        void F(long? x);
        void F(float? x);
        void F(double? x);
        void F(decimal? x);
    }
}
