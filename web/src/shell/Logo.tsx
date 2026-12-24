import logo from '../assets/trident-logo.png'

/** The company logo in its own blue, so it always needs a white background. The file is 178 x 95 px: do not show it larger. */
export const Logo = ({ width }: { width: number }) => (
  <img className="logo" src={logo} alt="Trident Freight LLC" width={width} height={Math.round((width * 95) / 178)} />
)
