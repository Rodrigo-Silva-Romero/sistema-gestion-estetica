import { useEffect, useRef, useState } from "react";
import './inputs.css'


export const InputFile = ({ name, label }) => {
    const inputFileRef = useRef(null);
    const [selectedFile, setSelectedFile] = useState(null);
    const [previewUrl, setPreviewUrl] = useState(null);

    const handleClick = () => {
        inputFileRef.current.click();
    };

    const clearPreview = () => {
        setSelectedFile(null);
        setPreviewUrl((currentUrl) => {
            if (currentUrl) {
                URL.revokeObjectURL(currentUrl);
            }

            return null;
        });
    };

    const handleChange = (event) => {
        const file = event.target.files?.[0];

        if (!file) {
            clearPreview();
            return;
        }

        setSelectedFile(file);
        setPreviewUrl((currentUrl) => {
            if (currentUrl) {
                URL.revokeObjectURL(currentUrl);
            }

            return file.type.startsWith("image/") ? URL.createObjectURL(file) : null;
        });
    };

    useEffect(() => {
        const form = inputFileRef.current?.form;

        if (!form) {
            return;
        }

        form.addEventListener("reset", clearPreview);

        return () => {
            form.removeEventListener("reset", clearPreview);
        };
    }, []);

    useEffect(() => {
        return () => {
            if (previewUrl) {
                URL.revokeObjectURL(previewUrl);
            }
        };
    }, [previewUrl]);

    const formatFileSize = (size) => {
        if (size < 1024) {
            return `${size} B`;
        }

        if (size < 1024 * 1024) {
            return `${(size / 1024).toFixed(1)} KB`;
        }

        return `${(size / (1024 * 1024)).toFixed(1)} MB`;
    };

    return (
        <div className="form_group">

            <label>{label}</label>

            <button type="button" onClick={handleClick} className="input_form btn_input_file" style={{ cursor: "pointer" }}>
                <span>Cargar imagen</span>
                <i className="icon_file fa-solid fa-arrow-up-from-bracket" ></i>
            </button>

            <input type="file" name={name} accept="image/*" ref={inputFileRef} onChange={handleChange} style={{ display: "none" }} />

            {selectedFile && (
                <div className="input_file_feedback">
                    {previewUrl && (
                        <img
                            className="input_file_preview"
                            src={previewUrl}
                            alt={`Vista previa de ${selectedFile.name}`}
                        />
                    )}

                    <div className="input_file_info">
                        <span className="input_file_name">{selectedFile.name}</span>
                        <span className="input_file_size">{formatFileSize(selectedFile.size)}</span>
                    </div>
                </div>
            )}
        </div>
    );
}
