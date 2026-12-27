const highestScore = 5;

/** A CyFun score from 1 to 5 as a bar, with a line at the score that has to be reached. */
export function ScoreMeter({ score, target, label }: { score: number; target: number; label: string }) {
  const text = `${label}: ${score.toFixed(2)} of 5, target ${target.toFixed(2)}`;
  return (
    <div className="meter" role="img" aria-label={text} title={text}>
      <div className="meter-fill" style={{ width: `${(100 * score) / highestScore}%` }} />
      <div className="meter-target" style={{ left: `${(100 * target) / highestScore}%` }} />
    </div>
  );
}
