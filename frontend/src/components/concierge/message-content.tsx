import { Fragment } from "react";

type MessageBlock =
  | { kind: "paragraph"; lines: string[] }
  | { kind: "list"; ordered: boolean; items: string[] };

function renderInline(text: string) {
  return text.split(/(\*\*.+?\*\*)/g).map((part, index) =>
    part.startsWith("**") && part.endsWith("**")
      ? <strong key={index}>{part.slice(2, -2)}</strong>
      : <Fragment key={index}>{part}</Fragment>,
  );
}

export function MessageContent({ text, className, onChoice }: {
  text: string;
  className?: string;
  onChoice?: (choice: string) => void;
}) {
  const blocks: MessageBlock[] = [];
  let paragraphLines: string[] = [];
  let list: Extract<MessageBlock, { kind: "list" }> | null = null;

  const flushParagraph = () => {
    if (paragraphLines.length) blocks.push({ kind: "paragraph", lines: paragraphLines });
    paragraphLines = [];
  };
  const flushList = () => {
    if (list) blocks.push(list);
    list = null;
  };

  for (const line of text.replace(/\r\n?/g, "\n").split("\n")) {
    if (!line.trim()) {
      flushParagraph();
      flushList();
      continue;
    }

    const unordered = line.match(/^\s*[-*]\s+(.+)$/);
    const ordered = line.match(/^\s*\d+[.)]\s+(.+)$/);
    if (unordered || ordered) {
      flushParagraph();
      const isOrdered = Boolean(ordered);
      if (list && list.ordered !== isOrdered) flushList();
      list ??= { kind: "list", ordered: isOrdered, items: [] };
      const itemText = ordered?.[1] ?? unordered?.[1];
      if (itemText !== undefined) list.items.push(itemText);
      continue;
    }

    flushList();
    paragraphLines.push(line);
  }

  flushParagraph();
  flushList();
  const hasChoicePrompt = onChoice !== undefined && /\b(?:choose|select)\b.*\b(?:option|following|one|listed|below)\b/i.test(text);

  return <div className={className}>
    {blocks.map((block, blockIndex) => block.kind === "paragraph"
      ? <p key={blockIndex}>{block.lines.map((line, lineIndex) => <Fragment key={lineIndex}>{lineIndex > 0 && <br />}{renderInline(line)}</Fragment>)}</p>
      : hasChoicePrompt
        ? <div key={blockIndex} role="group" aria-label="Choose an option" className="mt-2 flex flex-wrap gap-2">
            {block.items.map((item, itemIndex) => {
              const choice = item.replace(/\*\*/g, "").trim();
              return <button key={itemIndex} type="button" onClick={() => onChoice(choice)} className="rounded-lg border border-[#d8ded8] bg-white px-3 py-2 text-left text-sm font-medium text-ink transition-colors hover:border-forest hover:bg-[#f2f6f1] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-forest">
                {renderInline(item)}
              </button>;
            })}
          </div>
        : block.ordered
        ? <ol key={blockIndex}>{block.items.map((item, itemIndex) => <li key={itemIndex}>{renderInline(item)}</li>)}</ol>
        : <ul key={blockIndex}>{block.items.map((item, itemIndex) => <li key={itemIndex}>{renderInline(item)}</li>)}</ul>)}
  </div>;
}
