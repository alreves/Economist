namespace Economist.Documents;

public static class DocumentIdCodec
{
    public const int TypeBitCount = 10;
    public const int TypeShift = 64 - TypeBitCount;
    public const ulong TypeMask = (1UL << TypeBitCount) - 1;
    public const ulong LocalIdMask = (1UL << TypeShift) - 1;

    public static ulong Compose(DocumentType documentType, ulong localId)
    {
        EnsureDocumentType(documentType);
        if (localId is <= 0 or > LocalIdMask)
        {
            throw new ArgumentOutOfRangeException(
                nameof(localId),
                "Локальный номер документа выходит за отведённый диапазон.");
        }

        return ((ulong)(int)documentType << TypeShift) | localId;
    }

    public static DocumentType GetDocumentType(ulong documentId)
    {
        if (documentId == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(documentId),
                "Нулевой идентификатор не содержит типа документа.");
        }

        var typeValue = (int)((documentId >> TypeShift) & TypeMask);
        if (!Enum.IsDefined(typeof(DocumentType), typeValue))
        {
            throw new ArgumentException(
                "Идентификатор содержит неизвестный тип документа.",
                nameof(documentId));
        }

        return (DocumentType)typeValue;
    }

    public static ulong GetLocalId(ulong documentId)
    {
        GetDocumentType(documentId);
        var localId = documentId & LocalIdMask;
        if (localId <= 0)
        {
            throw new ArgumentException(
                "Идентификатор не содержит локального номера документа.",
                nameof(documentId));
        }

        return localId;
    }

    public static void EnsureDocumentType(DocumentType documentType)
    {
        if (!Enum.IsDefined(documentType))
        {
            throw new ArgumentException("Тип документа указан неверно.", nameof(documentType));
        }
    }
}
