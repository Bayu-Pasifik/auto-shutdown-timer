import { useEffect, useRef, useState } from 'react'

/**
 * Clip-path reveal. Child is clipped until it scrolls into view,
 * then the clip-path transitions open.
 * variant: 'up' | 'left' | 'circle' | 'wipe'
 */
export default function Reveal({
  as: Tag = 'div',
  variant = 'up',
  delay = 0,
  className = '',
  children,
  ...rest
}) {
  const ref = useRef(null)
  const [shown, setShown] = useState(false)

  useEffect(() => {
    const el = ref.current
    if (!el) return
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      setShown(true)
      return
    }
    // IntersectionObserver treats a fully clipped target as not intersecting,
    // so the reveal would never fire. Measure the box ourselves instead.
    const check = () => {
      const r = el.getBoundingClientRect()
      if (r.top < window.innerHeight * 0.92 && r.bottom > 0) {
        setShown(true)
        cleanup()
      }
    }
    const cleanup = () => {
      window.removeEventListener('scroll', check)
      window.removeEventListener('resize', check)
    }
    window.addEventListener('scroll', check, { passive: true })
    window.addEventListener('resize', check)
    check()
    return cleanup
  }, [])

  return (
    <Tag
      ref={ref}
      className={`reveal reveal--${variant} ${shown ? 'is-in' : ''} ${className}`}
      style={{ '--delay': `${delay}ms` }}
      {...rest}
    >
      {children}
    </Tag>
  )
}
