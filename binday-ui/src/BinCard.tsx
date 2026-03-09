import type { BinCollection } from './types';

interface Props {
  bin: BinCollection;
}

function daysUntil(dateStr: string): number {
  // dateStr in format DD/MM/YYYY
  const [day, month, year] = dateStr.split('/').map(Number);
  const target = new Date(year, month - 1, day);
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return Math.round((target.getTime() - today.getTime()) / 86_400_000);
}

function formatDisplayDate(dateStr: string): string {
  const [day, month, year] = dateStr.split('/').map(Number);
  return new Date(year, month - 1, day).toLocaleDateString('en-GB', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  });
}

export default function BinCard({ bin }: Props) {
  const days = daysUntil(bin.nextCollectionDate);
  const isToday = days === 0;
  const isTomorrow = days === 1;
  const isSoon = days <= 3 && days >= 0;

  let daysLabel = `${days} day${days !== 1 ? 's' : ''} away`;
  if (isToday) daysLabel = 'Today!';
  else if (isTomorrow) daysLabel = 'Tomorrow!';

  return (
    <div
      className={`bin-card ${isSoon ? 'bin-card--soon' : ''}`}
      style={{ borderTopColor: bin.colour }}
    >
      <div className="bin-card__icon" style={{ backgroundColor: bin.colour }}>
        {bin.icon ?? '🪣'}
      </div>
      <div className="bin-card__body">
        <h3 className="bin-card__type">{bin.binType}</h3>
        <p className="bin-card__date">{formatDisplayDate(bin.nextCollectionDate)}</p>
        <span className={`bin-card__badge ${isToday || isTomorrow ? 'bin-card__badge--urgent' : ''}`}>
          {daysLabel}
        </span>
      </div>
    </div>
  );
}
