const PATHS = {
  upload: 'M12 16V5M7 9l5-5 5 5M4 16v4h16v-4',
  contract: 'M6 3h9l4 4v14H6zM14 3v5h5M9 13h7M9 17h5',
  quote: 'M5 4h14v16H5zM8 8h8M8 12h8M8 16h4',
  template: 'M4 5h16v5H4zM4 14h7v6H4zM15 14h5v6h-5z',
  approval: 'M12 3l8 3v6c0 5-4 8-8 9-4-1-8-4-8-9V6zM9 12l2 2 4-4',
  lead: 'M9 11a4 4 0 100-8 4 4 0 000 8zM2 21c0-4 3-7 7-7s7 3 7 7M17 4a4 4 0 010 7M19 15c2 1 3 3 3 6',
  data: 'M4 6c0-2 16-2 16 0s-16 2-16 0zM4 6v12c0 2 16 2 16 0V6M4 12c0 2 16 2 16 0',
  signOut: 'M14 4h5v16h-5M10 8l-4 4 4 4M6 12h9',
  collapse: 'M4 5h16v14H4zM9 5v14M16 10l-2 2 2 2',
  expand: 'M4 5h16v14H4zM9 5v14M14 10l2 2-2 2',
  menu: 'M4 7h16M4 12h16M4 17h16',
}
export type IconName = keyof typeof PATHS

const stroke = { fill: 'none', stroke: 'currentColor', strokeLinecap: 'round', strokeLinejoin: 'round' } as const

export const Icon = ({ name }: { name: IconName }) => (
  <svg className="icon" width="22" height="22" viewBox="0 0 24 24" strokeWidth="1.7" {...stroke} aria-hidden="true"><path d={PATHS[name]} /></svg>
)

/** Placeholder mark until the company logo file is added. */
export const Brand = () => (
  <span className="brand">
    <svg width="34" height="34" viewBox="0 0 34 34" strokeWidth="2.6" {...stroke} aria-hidden="true">
      <path d="M17 30V5M7 9v6c0 5 4 8 10 8s10-3 10-8V9M13 8l4-4 4 4" /></svg>
    <span className="label">Trident Freight</span>
  </span>
)
