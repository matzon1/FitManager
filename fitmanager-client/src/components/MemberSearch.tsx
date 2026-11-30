import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Search } from "lucide-react";
import Badge from "./ui/Badge";
import { Input } from "./ui/Field";
import { membersApi } from "../api/endpoints";
import { useDebounce } from "../hooks/useDebounce";
import { stateLabel, stateTone } from "../utils/memberships";
import type { MemberListItem } from "../types";

type Props = {
  onSelect: (member: MemberListItem) => void;
};

export default function MemberSearch({ onSelect }: Props) {
  const [text, setText] = useState("");
  const debounced = useDebounce(text.trim(), 300);
  // Less than 2 letters = no search
  const term = debounced.length >= 2 ? debounced : "";

  const { data, isFetching } = useQuery({
    queryKey: ["members", term, 1],
    queryFn: () => membersApi.getPage(term, 1),
    enabled: term !== "",
  });
  const results = term === "" ? [] : (data?.items ?? []);
  const total = data?.totalCount ?? 0;

  return (
    <div>
      <div className="relative">
        <Search
          size={16}
          className="absolute left-3 top-1/2 -translate-y-1/2 text-muted"
        />
        <Input
          className="pl-9"
          type="search"
          autoFocus
          aria-label="Search member"
          placeholder="Search a member by name (or email with @)"
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={(e) => {
            // Enter picks the first result
            if (e.key === "Enter" && results.length > 0) {
              e.preventDefault();
              onSelect(results[0]);
            }
          }}
        />
      </div>

      {text.trim().length < 2 && (
        <p className="text-sm text-muted mt-3">Type at least 2 letters.</p>
      )}

      {term !== "" && !isFetching && results.length === 0 && (
        <p className="text-sm text-muted mt-3">No members found.</p>
      )}

      {results.length > 0 && (
        <ul className="mt-3 border border-border rounded-lg divide-y divide-border overflow-hidden">
          {results.map((m) => (
            <li key={m.id}>
              <button
                type="button"
                onClick={() => onSelect(m)}
                className="w-full flex items-center justify-between gap-3 px-4 py-3 text-left hover:bg-surface-2"
              >
                <span className="text-foreground font-medium">
                  {m.firstName} {m.lastName}
                  <span className="ml-2 text-xs text-muted font-normal">
                    {m.email}
                  </span>
                </span>
                <Badge tone={stateTone[m.membershipState]}>
                  {stateLabel[m.membershipState]}
                </Badge>
              </button>
            </li>
          ))}
        </ul>
      )}

      {total > results.length && <p className="text-xs text-muted mt-2"></p>}
    </div>
  );
}
