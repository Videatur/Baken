import { type ReactNode, useEffect } from 'react';

/** Title of a page, with its main buttons on the right. */
export function PageHeader({
  title,
  intro,
  children,
}: {
  title: string;
  intro?: string;
  children?: ReactNode;
}) {
  useEffect(() => {
    document.title = `${title} | Baken`;
  }, [title]);

  return (
    <header className="page-header">
      <div>
        <h1>{title}</h1>
        {intro && <p className="muted">{intro}</p>}
      </div>
      {children && <div className="buttons">{children}</div>}
    </header>
  );
}
