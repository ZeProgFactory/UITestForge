using System.Text;

namespace UITestForge.Helpers;

internal sealed class BoundedOutputBuffer(int capacity)
{
   private readonly StringBuilder _text = new();
   public bool WasTruncated { get; private set; }
   public int Length => _text.Length;

   public void Append(string text)
   {
      _text.Append(text);
      if (_text.Length > capacity)
      {
         _text.Remove(0, _text.Length - capacity);
         WasTruncated = true;
      }
   }

   public void Clear()
   {
      _text.Clear();
      WasTruncated = false;
   }

   public override string ToString() => _text.ToString();
}
