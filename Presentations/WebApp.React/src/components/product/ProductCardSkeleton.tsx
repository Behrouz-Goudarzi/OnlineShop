// skill: loading-states
// Placeholder with the same footprint as ProductCard. Hidden from assistive tech; the
// surrounding grid announces its own busy state.
import styles from './ProductCardSkeleton.module.css';

export function ProductCardSkeleton() {
  return (
    <div className={styles.card} aria-hidden="true">
      <div className={`${styles.media} shimmer`} />
      <div className={styles.body}>
        <div className={`${styles.line} ${styles.title} shimmer`} />
        <div className={`${styles.line} ${styles.titleShort} shimmer`} />
        <div className={`${styles.line} ${styles.meta} shimmer`} />
        <div className={`${styles.line} ${styles.price} shimmer`} />
        <div className={`${styles.action} shimmer`} />
      </div>
    </div>
  );
}
