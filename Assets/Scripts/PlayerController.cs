using UnityEngine;

public class PlayerController : CombatActor
{
    [SerializeField, Min(1f)] private float turnDegreesPerSecond = 240f;
    [SerializeField, Min(1f)] private float coastTurnDegreesPerSecond = 900f;

    // Stop turning immediately on release, retaining the exact intermediate angle.
    private Vector2 Steer(Vector2 axes, float seconds, bool sliding)
    {
        if (axes.sqrMagnitude < .01f || InAttack) return SprintDirection;
        float current = Mathf.Atan2(SprintDirection.y, SprintDirection.x) * Mathf.Rad2Deg;
        float target = Mathf.Atan2(axes.y, axes.x) * Mathf.Rad2Deg;
        float speed = sliding ? coastTurnDegreesPerSecond : turnDegreesPerSecond;
        float next = Mathf.MoveTowardsAngle(current, target, speed * seconds) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(next), Mathf.Sin(next));
    }

    protected override Command ReadCommand()
    {
        Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Command command = new Command { move = move };
        command.sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        command.defend = Input.GetKeyDown(KeyCode.Space);
        command.magic = Input.GetKeyDown(magicSkillKey);
        command.ranged = Input.GetMouseButtonDown(1);
        command.melee = Input.GetMouseButtonDown(0);
        return AimCommand(command);
    }

    protected Command AimCommand(Command command)
    {
        Vector2 move = command.move;
        bool sliding = !command.sprint && CanCoast;
        bool strike = command.melee || command.ranged || command.magic;
        command.aim = sliding && strike && !InAttack && move.sqrMagnitude > .01f
            ? move.normalized : Steer(move, Time.deltaTime, sliding);
        return command;
    }
}
