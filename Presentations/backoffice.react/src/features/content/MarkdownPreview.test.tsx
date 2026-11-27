import { describe, expect, it } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MarkdownPreview } from './MarkdownPreview';

describe('MarkdownPreview', () => {
  it('renders markdown but strips raw HTML and javascript links', () => {
    const { container } = render(
      <MarkdownPreview
        value={'## عنوان\n\nمتن **پررنگ**\n\n<script>alert(1)</script>\n\n[بد](javascript:alert(1))\n\n<img src=x onerror="alert(1)">'}
      />
    );

    expect(screen.getByRole('heading', { name: 'عنوان' })).toBeInTheDocument();
    expect(screen.getByText('پررنگ').tagName).toBe('STRONG');
    expect(container.querySelector('script')).toBeNull();
    expect(container.querySelector('img')).toBeNull();
    const link = screen.getByText('بد').closest('a');
    expect(link?.getAttribute('href') ?? '').not.toContain('javascript:');
  });
});
