import type { MembershipPlan } from "../types";

interface Props {
  plans: MembershipPlan[];
  value: number;
  onChange: (id: number) => void;
}

export default function PlanPicker({ plans, value, onChange }: Props) {
  return (
    <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
      {plans.map((p) => {
        const selected = p.id === value;
        return (
          <button
            key={p.id}
            type="button"
            aria-pressed={selected}
            onClick={() => onChange(p.id)}
            className={`text-left rounded-lg border p-3 transition-colors ${
              selected
                ? "border-primary bg-primary/10"
                : "border-border hover:bg-surface-2"
            }`}
          >
            <div className="font-medium text-foreground">{p.name}</div>
            <div className="text-lg font-semibold text-foreground">
              ${p.price.toFixed(2)}
            </div>
            <div className="text-xs text-muted">
              {p.durationMonths} {p.durationMonths === 1 ? "month" : "months"}
            </div>
          </button>
        );
      })}
    </div>
  );
}
