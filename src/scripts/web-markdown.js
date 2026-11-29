(function () {
  var includeImages = __INCLUDE_IMAGES__, images = [], seen = new Map();
  var prefix = 'FEDATATHER_IMAGE_' + Math.random().toString(36).slice(2) + '_';
  function escape(s) { return String(s || '').replace(/\\/g, '\\\\').replace(/([`*_[\]<>])/g, '\\$1'); }
  function text(s) { return escape(String(s || '').replace(/\s+/g, ' ')); }
  function children(el) { return Array.from(el.childNodes).map(convert).join(''); }
  function block(s) { return '\n\n' + s.trim() + '\n\n'; }
  function convert(n) {
    if (n.nodeType === 3) return text(n.nodeValue);
    if (n.nodeType !== 1) return '';
    var tag = n.tagName.toLowerCase();
    if (/^(script|style|noscript|template|svg|canvas|iframe|input|textarea|select|button|head)$/.test(tag) ||
        n.id.indexOf('__fedatather') === 0 || n.hidden || n.getAttribute('aria-hidden') === 'true') return '';
    var style = getComputedStyle(n);
    if (style.display === 'none' || style.visibility === 'hidden') return '';
    if (tag === 'img') {
      if (!includeImages) return '';
      var url = n.currentSrc || n.src;
      if (!url) return '';
      var image = seen.get(url);
      if (!image) {
        image = { url: url, marker: prefix + images.length + '_END', alt: text(n.alt), data: '' };
        // Blob URLs are absent from the resource cache. A readable loaded image can be captured locally.
        if (url.indexOf('blob:') === 0 && n.complete && n.naturalWidth && n.naturalWidth * n.naturalHeight <= 16000000) {
          try { var c = document.createElement('canvas'); c.width = n.naturalWidth; c.height = n.naturalHeight;
            c.getContext('2d').drawImage(n, 0, 0); image.data = c.toDataURL('image/png'); } catch (e) {}
        }
        seen.set(url, image); images.push(image);
      }
      return '\n\n' + image.marker + '\n\n';
    }
    if (tag === 'pre') {
      var raw = n.textContent.replace(/\r\n/g, '\n'), fence = '```';
      while (raw.indexOf(fence) >= 0) fence += '`';
      return '\n\n' + fence + '\n' + raw.replace(/\n$/, '') + '\n' + fence + '\n\n';
    }
    if (tag === 'code') {
      var raw = n.textContent, fence = '`';
      while (raw.indexOf(fence) >= 0) fence += '`';
      return fence + ' ' + raw.replace(/\n/g, ' ') + ' ' + fence;
    }
    if (tag === 'ul' || tag === 'ol') {
      var start = Number(n.getAttribute('start')) || 1;
      return block(Array.from(n.children).filter(function (c) { return c.tagName === 'LI'; }).map(function (li, i) {
        var marker = tag === 'ol' ? (start + i) + '. ' : '- ';
        return marker + children(li).trim().replace(/\n/g, '\n' + ' '.repeat(marker.length));
      }).join('\n'));
    }
    if (tag === 'table') {
      var rows = Array.from(n.rows).map(function (r) { return Array.from(r.cells).map(function (c) {
        return children(c).trim().replace(/\n+/g, ' ').replace(/\|/g, '\\|');
      }); });
      if (!rows.length) return '';
      var width = Math.max.apply(null, rows.map(function (r) { return r.length; }));
      function row(r) { while (r.length < width) r.push(''); return '| ' + r.join(' | ') + ' |'; }
      var lines = [row(rows[0]), row(Array(width).fill('---'))];
      rows.slice(1).forEach(function (r) { lines.push(row(r)); });
      return block(lines.join('\n'));
    }
    var s = children(n);
    if (/^h[1-6]$/.test(tag)) return block('#'.repeat(Number(tag[1])) + ' ' + s.trim());
    if (tag === 'br') return '\n';
    if (tag === 'hr') return '\n\n---\n\n';
    if (tag === 'strong' || tag === 'b') return s.trim() ? '**' + s.trim() + '**' : '';
    if (tag === 'em' || tag === 'i') return s.trim() ? '*' + s.trim() + '*' : '';
    if (tag === 'del' || tag === 's') return '~~' + s.trim() + '~~';
    if (tag === 'a' && s.trim() && /^(https?:|mailto:|file:)/i.test(n.href))
      return '[' + s.trim() + '](<' + n.href.replace(/</g, '%3C').replace(/>/g, '%3E') + '>)';
    if (tag === 'blockquote') return block(s.trim().replace(/^/gm, '> '));
    if (/^(p|div|section|article|main|header|footer|nav|aside|figure|figcaption|dl|dt|dd)$/.test(tag)) return s.trim() ? block(s) : '';
    return s;
  }
  var root = document.querySelector('main') || document.querySelector('article') || document.body;
  return { title: document.title, url: location.href, markdown: root ? convert(root).trim() + '\n' : '', images: images };
})();
