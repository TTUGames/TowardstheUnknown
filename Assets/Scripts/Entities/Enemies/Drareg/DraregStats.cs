using UnityEngine;

[RequireComponent(typeof(DraregAI))]
public class DraregStats : EnemyStats {
	[SerializeField] private int phaseTransitionThreshold;

	private DraregAI ai;

	public bool IsInSecondPhase => ai != null && ai.IsInSecondPhase;

	public override bool CanDie => base.CanDie && IsInSecondPhase;

	/// <summary>
	/// The health at which the first phase ends: no blow takes it lower, the rest is lost (OnDamageTaken)
	/// </summary>
	public int PhaseThreshold => phaseTransitionThreshold;

	/// <summary>
	/// The health a blow of <paramref name="loss"/> would really take: in the first phase, no more than down to the threshold
	/// </summary>
	public override int CappedLoss(int loss) => IsInSecondPhase ? loss : Mathf.Clamp(currentHealth - phaseTransitionThreshold, 0, loss);

	/// <summary>
	/// A blow of <paramref name="loss"/> would end the first phase
	/// </summary>
	public bool WouldShed(int loss) => !IsInSecondPhase && currentHealth - loss <= phaseTransitionThreshold;

	public override void Start() {
		base.Start();
		ai = GetComponent<DraregAI>();
	}

	protected override void Die()
	{
		base.Die();
		GameEvents.EndRun(true);
	}

	protected override void OnDamageTaken(int amount) {
		if (!ai.IsInSecondPhase && currentHealth <= phaseTransitionThreshold) {
			currentHealth = phaseTransitionThreshold;
			ai.SwitchToSecondPhase();
		}
		base.OnDamageTaken(amount);
	}
}
