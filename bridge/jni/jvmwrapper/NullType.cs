
namespace DarkNotes
{
	internal class NullType : JavaType
	{
		public override bool IsAssignableFrom(JavaType other)
		{
			return true;
		}

		public override string JniClassName
		{
			get { return null; }
		}
	}
}
