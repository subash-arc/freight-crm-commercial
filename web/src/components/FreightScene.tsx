import type { CSSProperties, ReactNode } from 'react'

// Login picture: a plane, a container ship and a truck pass their shipment milestones. Motion lives in login.css;
// the stops below (20, 35, 50, 65, 80 % of each path) must match the keyframes there.

const X = [90, 260, 430, 600, 770]
const AIR: [number, number][] = [[84, 167], [255, 134], [427, 118], [600, 121], [773, 142]]
const level = (y: number) => X.map((x): [number, number] => [x, y])

function Lane({ mode, path, stops, labels, children }: {
  mode: 'air' | 'sea' | 'land'; path: string; stops: [number, number][]; labels: string[]; children: ReactNode
}) {
  return (
    <g className={`lane ${mode}`}>
      <path className="route" d={path} />
      <path className="trail" d={path} pathLength={100} />
      {stops.map(([x, y], i) => (
        <g key={labels[i]} className={`stop s${i + 1}`}>
          <circle className="ring" cx={x} cy={y} r={7} />
          <circle className="reached" cx={x} cy={y} r={7} />
          <circle className="pulse" cx={x} cy={y} r={8} />
          <text x={x} y={y + 30} textAnchor="middle">{labels[i]}</text>
        </g>
      ))}
      <g className="mover" style={{ offsetPath: `path('${path}')` } as CSSProperties}>{children}</g>
    </g>
  )
}

const CONTAINERS = [[0, 8], [0, 8], [1, 6], [2, 4]].flatMap(([start, count], row) =>
  Array.from({ length: count }, (_, i) => ({ x: -70 + (start + i) * 17, y: -49 - row * 12, tone: ['white', 'pale', 'mid'][(i * 2 + row) % 3] })))

const Plane = () => (
  <g transform="translate(0 -42) scale(1.15)">
    <path className="mid" d="M10 -8L-10 -27L-1 -27L28 -8Z" />
    <path className="pale" d="M-50 -3L-64 -31L-51 -31L-30 -9Z" />
    <path className="white" d="M-62 1C-52 -8 -34 -10 -6 -10H34C50 -10 60 -4 62 1C58 8 46 10 30 10H-32C-48 9 -58 6 -62 1Z" />
    <path className="pale" d="M-62 1C-52 5 -40 5 62 1C58 8 46 10 30 10H-32C-48 9 -58 6 -62 1Z" />
    <path className="blue" d="M44 -7C51 -6 55 -4 57 -2H44Z" />
    <rect className="white" x="-6" y="9" width="21" height="9" rx="4.5" />
    <path className="white" d="M12 3L-26 28H-14L30 4Z" />
  </g>
)

const Ship = () => (
  <g transform="translate(0 -5) scale(1.15)">
    {CONTAINERS.map(c => <rect key={`${c.x} ${c.y}`} className={c.tone} x={c.x} y={c.y} width="16" height="11" />)}
    <path className="white" d="M-100 -38V-84H-78V-38Z" />
    <path className="pale" d="M-104 -84H-74V-91H-104Z" />
    <path className="mid" d="M-92 -91V-104H-84V-91Z" />
    <path className="blue" d="M-97 -78H-81V-73H-97Z" />
    <path className="white" d="M-108 -38H76L112 -46C108 -28 100 -12 90 0H-98C-104 -10 -107 -24 -108 -38Z" />
    <path className="mid" d="M-104 -14H98C96 -9 93 -4 90 0H-98C-101 -4 -103 -9 -104 -14Z" />
  </g>
)

const Truck = () => (
  <g transform="translate(0 -9) scale(1.1)">
    <rect className="blue" x="-80" y="-56" width="106" height="44" rx="2" />
    {[-70, -58, -46, -34, -22, -10, 2, 14].map(x => <rect key={x} className="mid" x={x - 1} y="-50" width="2" height="32" />)}
    <rect className="deep" x="-80" y="-12" width="146" height="5" />
    <path className="blue" d="M32 -10V-48H50C54 -48 56 -46 58 -42L66 -26V-10Z" />
    <path className="white" d="M44 -42H51L58 -27H44Z" />
    {[-64, -44, 14, 50].map(x => <g key={x}><circle className="deep" cx={x} cy="-3" r="8.5" /><circle className="white" cx={x} cy="-3" r="3.5" /></g>)}
  </g>
)

export const FreightScene = () => (
  <svg className="scene" viewBox="0 0 860 640" preserveAspectRatio="xMidYMax meet" role="img"
    aria-label="A cargo plane, a container ship and a truck moving past their shipment milestones">
    <g className="far">
      <path d="M150 330V296H172V330ZM178 330V270H190V260H200V330ZM206 330V300H232V330ZM240 330V282H252L262 266V330ZM270 330V240H276V206H281V168H284V120H286V168H289V206H294V240H300V330ZM308 330V288H330V330ZM336 330V262C348 262 358 280 360 330ZM368 330V304H396V330Z" />
      {[690, 770, 850].map(x => (
        <path key={x} transform={`translate(${x} 0)`} d="M0 330V262H-46V256H0V236H5V256H40V262H34V330H29V292H5V330ZM5 262V286H29V262Z" />
      ))}
    </g>
    <rect className="deep" x="-3000" y="329" width="6860" height="400" />
    <g className="waves">
      <path d="M-3000 352H3860" strokeDasharray="46 130 18 90" />
      <path className="back" d="M-3000 388H3860" strokeDasharray="70 190 26 140" />
      <path d="M-3000 492H3860" strokeDasharray="46 150 18 70" />
    </g>
    <path className="white" d="M-3000 508C-1400 508 -700 508 -300 505C100 501 300 516 560 509C760 502 1000 508 3860 508V1400H-3000Z" />
    <Lane mode="sea" path="M-136 440H997" stops={level(440)} labels={['Gate in', 'Sailed', 'Transhipped', 'Discharged', 'Cleared']}><Ship /></Lane>
    <Lane mode="air" path="M-136 236Q430 20 997 196" stops={AIR} labels={['Booked', 'Uplifted', 'In transit', 'Landed', 'Cleared']}><Plane /></Lane>
    <Lane mode="land" path="M-136 594H997" stops={level(594)} labels={['Loaded', 'Departed', 'At border', 'Cleared', 'Delivered']}><Truck /></Lane>
  </svg>
)
