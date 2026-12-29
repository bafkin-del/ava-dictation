//! Optional local VAD worker. One byte per PCM packet, 16 kHz signed little endian mono.
use std::io::{self, Read, Write};
use tinyasr::{Vad, VadState};

fn main() -> io::Result<()> {
    let dir = std::env::current_exe()?.parent().unwrap().to_owned();
    let data = std::fs::read(dir.join("silero_vad.onnx"))?;
    let detector = Vad::from_onnx(&data).map_err(io::Error::other)?;
    let mut state = VadState::new();
    let mut input = io::stdin().lock();
    let mut output = io::stdout().lock();
    let mut frame = [0f32; 512];
    let mut bytes = [0u8; 16000];
    let mut count = 0;
    let mut len = [0u8; 4];
    while input.read_exact(&mut len).is_ok() {
        let n = u32::from_le_bytes(len) as usize;
        if n == 0 || n > bytes.len() || n % 2 != 0 { break; }
        input.read_exact(&mut bytes[..n])?;
        let mut speech = false;
        for pair in bytes[..n].chunks_exact(2) {
            frame[count] = i16::from_le_bytes([pair[0],pair[1]]) as f32 / 32768.0;
            count += 1;
            if count == 512 {
                if detector.chunk(&mut state, &frame) >= 0.5 { speech = true; }
                count = 0;
            }
        }
        output.write_all(&[speech as u8])?;
        output.flush()?;
    }
    Ok(())
}
