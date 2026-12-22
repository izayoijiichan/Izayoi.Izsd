#nullable enable
namespace Izayoi.Izsd.Internal.Serialization
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    internal sealed class PrefixedReadStream : Stream
    {
        private readonly Stream _source;
        private readonly byte[] _prefix;
        private readonly int _prefixLength;
        private int _position;

        public PrefixedReadStream(Stream source, byte[] prefix, int prefixLength)
        {
            _source = source;
            _prefix = prefix;
            _prefixLength = prefixLength;
        }

        public override bool CanRead => _source.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
            => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_position < _prefixLength && count > 0)
            {
                int length = Math.Min(count, _prefixLength - _position);
                Array.Copy(_prefix, _position, buffer, offset, length);
                _position += length;
                return length;
            }
            return _source.Read(buffer, offset, count);
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_position < _prefixLength && count > 0)
            {
                int length = Math.Min(count, _prefixLength - _position);
                Array.Copy(_prefix, _position, buffer, offset, length);
                _position += length;
                return length;
            }
            return await _source.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_position < _prefixLength && buffer.Length > 0)
            {
                int length = Math.Min(buffer.Length, _prefixLength - _position);
                _prefix.AsMemory(_position, length).CopyTo(buffer);
                _position += length;
                return new ValueTask<int>(length);
            }
            return _source.ReadAsync(buffer, cancellationToken);
        }

        public override long Seek(long offset, SeekOrigin origin)
            => throw new NotSupportedException();

        public override void SetLength(long value)
            => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
            => throw new NotSupportedException();
    }
}
