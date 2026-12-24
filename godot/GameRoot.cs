using Godot;
using Raylib_cs;

public partial class GameRoot : Node
{
    IEnumerator<int>? game;
    bool stopped;

    public override void _Ready()
    {
        Raylib.StartHost(this);
        GetTree().AutoAcceptQuit = false;
        string[] args = OS.GetCmdlineUserArgs();
        if (args.Contains("--test"))
        {
            try
            {
                Eden.Test();
                GetTree().Quit();
            }
            catch (Exception error)
            {
                GD.PushError(error.ToString());
                GetTree().Quit(1);
            }
            stopped = true;
            return;
        }
        game = Eden.Play(args.Contains("--demo")).GetEnumerator();
    }

    public override void _Input(InputEvent input) => Raylib.ReadInput(input);

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            Raylib.RequestClose();
    }

    public override void _Process(double delta)
    {
        if (stopped || game == null)
            return;
        Raylib.FrameTime = (float)delta;
        try
        {
            if (game.MoveNext())
                return;
            stopped = true;
            game.Dispose();
            GetTree().Quit();
        }
        catch (Exception error)
        {
            stopped = true;
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
        finally
        {
            Raylib.EndInputFrame();
        }
    }
}
