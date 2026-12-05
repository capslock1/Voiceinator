
namespace Voiceinator;

public interface IInputState
{
	public void Update(MenuHandler handler);
	public void OnStateExit();
}
