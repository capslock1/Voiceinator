
namespace Voiceinator;

public class DoNothing : IInputState
{
	void IInputState.OnStateExit(){}
	void IInputState.Update(MenuHandler handler){}
}
